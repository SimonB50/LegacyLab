using System;
using System.IO;
using System.Linq;

using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace LegacyLab.Patcher;

/// <summary>
/// Injects the LegacyLab <c>Bootstrap</c> class into the game's <c>Assembly-CSharp.dll</c> and calls
/// <c>Bootstrap.Load()</c> at the start of <c>ServerConsole.Start</c>.
/// Based on the original patcher created by KadeDev.
/// </summary>
/// <remarks>
/// Usage: <c>LegacyLab.Patcher &lt;Assembly-CSharp.dll&gt; [LegacyLab.Bootstrap.dll] [output.dll]</c>.
/// <list type="bullet">
/// <item>The bootstrap assembly defaults to <c>LegacyLab.Bootstrap.dll</c> in the working directory.</item>
/// <item>The output defaults to <c>Assembly-CSharp-LegacyLab.dll</c> next to the input assembly.</item>
/// </list>
/// Without arguments the patcher asks for the input path interactively.
/// </remarks>
internal static class Patcher
{
    private const string BootstrapTypeName = "Bootstrap";
    private const string BootstrapEntryPoint = "Load";
    private const string HookTypeName = "ServerConsole";
    private const string HookMethodName = "Start";

    private static int Main(string[] args)
    {
        bool interactive = args.Length == 0;

        try
        {
            string gameAssemblyPath = interactive ? Prompt("Provide the location of Assembly-CSharp.dll:") : args[0];
            string bootstrapPath = args.Length > 1 ? args[1] : Path.Combine(Directory.GetCurrentDirectory(), "LegacyLab.Bootstrap.dll");
            string outputPath = args.Length > 2
                ? args[2]
                : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(gameAssemblyPath))!, "Assembly-CSharp-LegacyLab.dll");

            Patch(gameAssemblyPath, bootstrapPath, outputPath);

            Console.WriteLine($"Patching completed successfully: {outputPath}");
            return 0;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Patching failed: {exception}");

            if (interactive)
                Console.Read();

            return 1;
        }
    }

    private static void Patch(string gameAssemblyPath, string bootstrapPath, string outputPath)
    {
        if (!File.Exists(gameAssemblyPath))
            throw new FileNotFoundException("Game assembly not found.", gameAssemblyPath);

        if (!File.Exists(bootstrapPath))
            throw new FileNotFoundException("Bootstrap assembly not found.", bootstrapPath);

        // Read into memory so the output may overwrite the input and no file handles are kept open.
        ModuleDefMD module = ModuleDefMD.Load(File.ReadAllBytes(gameAssemblyPath));
        module.Context = ModuleDef.CreateModuleContext();
        ((AssemblyResolver)module.Context.AssemblyResolver).AddToCache(module);
        Console.WriteLine($"Loaded {module.Name}");

        ModuleDefMD bootstrap = ModuleDefMD.Load(File.ReadAllBytes(bootstrapPath));
        Console.WriteLine($"Loaded {bootstrap.Name}");

        TypeDef bootstrapType = bootstrap.Types.FirstOrDefault(type => type.Name == BootstrapTypeName)
            ?? throw new InvalidOperationException($"Type '{BootstrapTypeName}' not found in {bootstrap.Name}.");

        // Move the type from the bootstrap module into the game module.
        bootstrap.Types.Remove(bootstrapType);
        bootstrapType.DeclaringType = null;
        module.Types.Add(bootstrapType);
        Console.WriteLine($"Injected \"{bootstrapType.FullName}\"");

        MethodDef load = FindMethod(bootstrapType, BootstrapEntryPoint)
            ?? throw new InvalidOperationException($"Method '{BootstrapEntryPoint}' not found on {bootstrapType.FullName}.");

        TypeDef hookType = module.Types.FirstOrDefault(type => type.FullName == HookTypeName)
            ?? throw new InvalidOperationException($"Type '{HookTypeName}' not found in {module.Name}.");

        MethodDef hook = FindMethod(hookType, HookMethodName);
        if (hook is null)
        {
            hook = new MethodDefUser(
                HookMethodName,
                MethodSig.CreateInstance(module.CorLibTypes.Void),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Private | MethodAttributes.HideBySig)
            {
                Body = new CilBody { Instructions = { OpCodes.Ret.ToInstruction() } },
            };
            hookType.Methods.Add(hook);
        }

        hook.Body.Instructions.Insert(0, OpCodes.Call.ToInstruction(load));
        Console.WriteLine($"Hooked {hookType.FullName}.{HookMethodName}");

        module.Write(outputPath);
    }

    private static MethodDef FindMethod(TypeDef type, string name) => type.Methods.FirstOrDefault(method => method.Name == name);

    private static string Prompt(string message)
    {
        Console.WriteLine(message);
        return Console.ReadLine()?.Trim().Trim('"');
    }
}
