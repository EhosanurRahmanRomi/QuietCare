using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Management;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

namespace QuietCare;

// Only this one-purpose process needs Lenovo WMI privileges. No commands, files or scripts cross the pipe.
public sealed class FanLink : IDisposable
{
    const string Prefix="QuietCare.Rpm.";
    CancellationTokenSource cancel;
    long sample;
    int cpu=-1,gpu=-1;
    public bool Running=>cancel!=null;
    public string Status{get;private set;}="Allow Lenovo fan readings for this session.";
    public void CopyTo(Snapshot s)
    {
        if(!Running||sample==0||Environment.TickCount64-sample>7500)return;
        if(cpu is >=0 and <=25000)s.Sensors["fan1"]=cpu;
        if(gpu is >=0 and <=25000)s.Sensors["fan2"]=gpu;
    }
    public async Task Start()
    {
        if(Running)return;
        using var cts=new CancellationTokenSource();
        cancel=cts;
        var token=cts.Token;
        Status="Waiting for Windows approval…";
        try{
            string nonce=Guid.NewGuid().ToString("N");
            // CurrentUserOnly also requires equal elevation on some Windows builds.
            // The random, inbound-only pipe accepts exactly two bounded RPM integers.
            using var pipe=new NamedPipeServerStream(Prefix+nonce,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096);
            var launch=new ProcessStartInfo(Environment.ProcessPath,"--fan-reader "+nonce+" "+Environment.ProcessId){
                UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Environment.SystemDirectory};
            using var child=await Task.Run(()=>Process.Start(launch),token);
            using var connect=CancellationTokenSource.CreateLinkedTokenSource(token);
            connect.CancelAfter(12000);
            await pipe.WaitForConnectionAsync(connect.Token);
            var buffer=new byte[8];
            while(!token.IsCancellationRequested){
                using var wait=CancellationTokenSource.CreateLinkedTokenSource(token);
                wait.CancelAfter(10000);
                await pipe.ReadExactlyAsync(buffer.AsMemory(),wait.Token);
                if(token.IsCancellationRequested)break;
                cpu=BitConverter.ToInt32(buffer,0);gpu=BitConverter.ToInt32(buffer,4);sample=Environment.TickCount64;
                Status="Lenovo fan readings active.";
            }
        }catch(Exception ex){
            if(cancel==cts)State.Log("RPM stream: "+ex.Message);
            if(cancel==cts)Status=ex is System.ComponentModel.Win32Exception{NativeErrorCode:1223}
                ?"Approval cancelled. Retry when ready.":"Fan data unavailable. Check Lenovo WMI support.";
        }finally{if(cancel==cts){cancel=null;sample=0;}}
    }
    public void Dispose()
    {
        var old=cancel;cancel=null;sample=0;old?.Cancel();
        Status="Allow Lenovo fan readings for this session.";
    }

    public static int Serve(string[] args)
    {
        if(args.Length!=3||!Guid.TryParseExact(args[1],"N",out var nonce)||!int.TryParse(args[2],out var pid)||pid<=0)return 64;
        try{
            using var parent=Process.GetProcessById(pid);
            if(!string.Equals(parent.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))return 64;
            using var pipe=new NamedPipeClientStream(".",Prefix+nonce.ToString("N"),PipeDirection.Out,
                PipeOptions.Asynchronous,TokenImpersonationLevel.Anonymous);
            pipe.Connect(4000);
            using var query=new ManagementObjectSearcher(@"root\wmi","SELECT * FROM LENOVO_OTHER_METHOD");
            using var instances=query.Get();
            foreach(ManagementObject device in instances)using(device){
                int Read(uint id){
                    using var args=device.GetMethodParameters("GetFeatureValue");
                    args["IDs"]=id;
                    using var result=device.InvokeMethod("GetFeatureValue",args,new InvokeMethodOptions{Timeout=TimeSpan.FromSeconds(3)});
                    if(result?["value"] is not uint rpm||rpm>25000)throw new InvalidDataException();
                    return (int)rpm;
                }
                do{
                    var pair=new byte[8];
                    BitConverter.TryWriteBytes(pair.AsSpan(),Read(0x04030001));
                    BitConverter.TryWriteBytes(pair.AsSpan(4),Read(0x04030002));
                    using var timeout=new CancellationTokenSource(4000);
                    pipe.WriteAsync(pair.AsMemory(),timeout.Token).AsTask().GetAwaiter().GetResult();
                }while(!parent.WaitForExit(2500));
                return 0;
            }
        }catch(ManagementException){return 3;}catch(UnauthorizedAccessException){return 4;}catch(IOException){return 5;}catch(Exception){return 1;}
        return 2;
    }
}
