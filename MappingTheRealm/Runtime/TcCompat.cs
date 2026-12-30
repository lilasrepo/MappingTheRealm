using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;
using CSTransform = FFXIVClientStructs.FFXIV.Client.LayoutEngine.Transform;

namespace MappingTheRealm;

internal sealed record IpcCaller(string InternalName);

internal sealed record IpcCallContext(IpcCaller? SourcePlugin);

// porting-note(api13): IPC providers have no GetContext() before API 14. An IPC function runs on the caller's own stack,
// so the caller is the nearest frame whose assembly was loaded by another plugin.
internal static class IpcCallerLookup
{
    private static readonly ConditionalWeakTable<AssemblyLoadContext, IpcCaller> Callers = new();
    private static readonly AssemblyLoadContext? Own = AssemblyLoadContext.GetLoadContext(typeof(IpcCallerLookup).Assembly);
    private static readonly AssemblyLoadContext? Host = AssemblyLoadContext.GetLoadContext(typeof(IDalamudPluginInterface).Assembly);

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static IpcCallContext? GetContext(this ICallGateProvider _)
    {
        foreach (var frame in new StackTrace(1, false).GetFrames())
        {
            if (frame.GetMethod()?.Module.Assembly is not { } assembly || assembly.IsDynamic ||
                AssemblyLoadContext.GetLoadContext(assembly) is not { } context ||
                context == Own || context == Host || context == AssemblyLoadContext.Default)
                continue;
            return new(Callers.GetValue(context, Identify));
        }
        return null;
    }

    private static IpcCaller Identify(AssemblyLoadContext context)
    {
        var plugins = Svc.PluginInterface.InstalledPlugins.Select(plugin => plugin.InternalName).ToHashSet(StringComparer.Ordinal);
        var names = context.Assemblies.Select(assembly => assembly.GetName().Name).OfType<string>().ToArray();
        return new(names.FirstOrDefault(plugins.Contains) ?? context.Name ?? names.FirstOrDefault() ?? "Unknown");
    }
}

internal static unsafe class TcLayout
{
    // CS 6966 calls it ColliderLayer7.
    internal const InstanceType WaterRange = (InstanceType)86;

    internal static bool IsActive(ILayoutInstance* instance) => (instance->Flags3 & 0x10) != 0;
}

// porting-note(api13): the fields after the shared base (0x80 / 0x30 bytes, equal in both versions) are upstream's names for
// game 7.5; not confirmed on the TC client.
[StructLayout(LayoutKind.Explicit, Size = 0xA0)]
internal struct ExitRangeLayoutInstance
{
    [FieldOffset(0x00)] public TriggerBoxLayoutInstance TriggerBoxLayoutInstance;
    [FieldOffset(0x86)] public ushort TerritoryType;
    [FieldOffset(0x8C)] public uint DestInstanceId;
    [FieldOffset(0x90)] public uint ReturnInstanceId;
    [FieldOffset(0x94)] public float PlayerRunningDirection;
}

[StructLayout(LayoutKind.Explicit, Size = 0xA0)]
internal struct MapRangeLayoutInstance
{
    [FieldOffset(0x00)] public TriggerBoxLayoutInstance TriggerBoxLayoutInstance;
}

[StructLayout(LayoutKind.Explicit, Size = 0x90)]
internal struct WaterRangeLayoutInstance
{
    [FieldOffset(0x00)] public TriggerBoxLayoutInstance TriggerBoxLayoutInstance;
    [FieldOffset(0x40)] public CSTransform Transform;
    [FieldOffset(0x70)] public short Priority;
}

[StructLayout(LayoutKind.Explicit, Size = 0x70)]
internal unsafe struct ClientPathLayoutInstance
{
    [FieldOffset(0x60)] public PathControlPoints* Data;
}

[StructLayout(LayoutKind.Explicit, Size = 0x70)]
internal unsafe struct PathControlPoints
{
    [FieldOffset(0x18)] public PathControlPoint* ControlPoints;
    [FieldOffset(0x20)] public short Count;
}

[StructLayout(LayoutKind.Explicit, Size = 0x10)]
internal struct PathControlPoint
{
    [FieldOffset(0x0)] public Vector3 Position;
    [FieldOffset(0xC)] public ushort Id;
    [FieldOffset(0xE)] public bool Select;
}
