using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

// Exercises the native substance factory without starting Unity.
static class Program
{
    static string managed;
    static void Main(string[] args)
    {
        if(args.Length<1)throw new ArgumentException("NativeBottle <Managed directory>");
        managed=Path.GetFullPath(args[0]);
        AppDomain.CurrentDomain.AssemblyResolve+=(_,eventArgs)=>
        {
            var name=new AssemblyName(eventArgs.Name);
            string path=Path.Combine(managed,name.Name+".dll");
            return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        try {Run();}
        catch(Exception error)
        {
            for(Exception e=error;e!=null;e=e.InnerException)Console.Error.WriteLine(e.GetType().FullName+": "+e.Message);
            Environment.ExitCode=1;
        }
    }
    static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Test(string name,System.Action action){action();Console.WriteLine("PASS "+name);}
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        string[] ids={"BaiyeDeuterium","BaiyeLiquidDeuterium","BaiyeTritium","BaiyeLiquidTritium",
            "BaiyeHelium4","BaiyeLiquidHelium4","BaiyeLiquidLithium6","BaiyeLithium6Vapor"};
        Console.WriteLine("Assembly-CSharp MVID: "+typeof(Substance).Module.ModuleVersionId);
        Test("bottle meter receives a valid animation array for all eight fluids",()=>
        {
            // A managed identity token only. Never invoke native Unity methods on it.
            var anim=(KAnimFile)RuntimeHelpers.GetUninitializedObject(typeof(KAnimFile));
            var field=typeof(Substance).GetField("anims",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
            var template=new Substance { anim=anim };
            foreach(string name in ids)
            {
                var state=name.Contains("Liquid")?Element.State.Liquid:Element.State.Gas;
                var result=Baiye.FusionPower.FusionSubstanceFactory.Create(name,state,template,default);
                var files=(KAnimFile[])field.GetValue(result);
                Assert(files!=null && files.Length>0 && ReferenceEquals(files[0],anim),name+" missing meter animation");
                Assert(ReferenceEquals(result.anim,anim) && result.elementID==(SimHashes)Hash.SDBMLower(name),name+" changed identity");
            }
            Assert(field.GetValue(template)==null,"template modified");
        });
        Test("array-only template supplies a private meter array",()=>
        {
            var anim=(KAnimFile)RuntimeHelpers.GetUninitializedObject(typeof(KAnimFile));
            var field=typeof(Substance).GetField("anims",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
            var template=new Substance();
            var original=new[]{anim};
            field.SetValue(template,original);
            var result=Baiye.FusionPower.FusionSubstanceFactory.Create("BaiyeTritium",Element.State.Gas,template,default);
            var files=(KAnimFile[])field.GetValue(result);
            Assert(!ReferenceEquals(files,original) && ReferenceEquals(files[0],anim),"missing fallback or aliased template");
            Assert(ReferenceEquals(field.GetValue(template),original),"template array replaced");
        });
    }
}
