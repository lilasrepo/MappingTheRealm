using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace MappingTheRealm.WorldTravel.GameInterop;

// porting-note(api13): members that CS 6966 does not name yet. Every offset here was checked against the TC client
// 2026.11.05 by comparing the game functions that use it with the international ones upstream's names come from.
internal static unsafe class TcInterop
{
    // MoveController.IsFlying compares its state (+0x40C on TC) with 1; that is Character.MovementState (0x1F0 + 0x40C).
    internal static bool IsFlying(Character* character) => character->MovementState == MovementStateOptions.Flying;

    internal static bool FlyingDisabled(TerritoryInfo* info) => *((byte*)info + 0x1E) != 0;
    internal static bool MountsAndOrnamentsDisabled(TerritoryInfo* info) => *((byte*)info + 0x1F) != 0;
}

[StructLayout(LayoutKind.Explicit, Size = 0xA0)]
internal unsafe struct TcAgentHousingPortal
{
    [FieldOffset(0x00)] internal AgentInterface AgentInterface;
    [FieldOffset(0x30)] internal uint ConfirmAddonId;
    [FieldOffset(0x38)] internal ushort TerritoryType;
    [FieldOffset(0x3C)] internal int SelectedWardIndex;

    internal static TcAgentHousingPortal* Instance() => (TcAgentHousingPortal*)AgentHousingPortal.Instance();
}

// CS 6966 has CurrentAetheryte / AetheryteCount at 4 / 8; the TC client reads them at 8 / 9 (AgentTelepotTown.TeleportToAetheryte).
[StructLayout(LayoutKind.Explicit)]
internal unsafe struct TcTelepotTownData
{
    internal const int EntryCapacity = 64;

    [FieldOffset(0x08)] internal byte CurrentAetheryte;
    [FieldOffset(0x09)] internal byte AetheryteCount;
    [FieldOffset(0x0C)] private Entry firstEntry;

    [System.Diagnostics.CodeAnalysis.UnscopedRef]
    internal Span<Entry> Entries => MemoryMarshal.CreateSpan(ref firstEntry, EntryCapacity);

    [StructLayout(LayoutKind.Explicit, Size = 0x18)]
    internal struct Entry
    {
        [FieldOffset(0x00)] internal uint AetheryteId;
        [FieldOffset(0x13)] internal bool IsLocked;
    }
}

[Flags]
internal enum MapRangeFlag2 : byte { FlyingDisabled = 0x80 }

[Flags]
internal enum MapRangeFlag3 : byte { MountsAndOrnamentsDisabled = 0x02 }

// Same base (TriggerBoxLayoutInstance, 0x80) as international; the fields after it are upstream's, not confirmed on TC.
[StructLayout(LayoutKind.Explicit, Size = 0xA0)]
internal struct MapRangeLayoutInstance
{
    [FieldOffset(0x00)] internal TriggerBoxLayoutInstance TriggerBoxLayoutInstance;
    [FieldOffset(0x88)] internal uint PlaceNameSpot;
    [FieldOffset(0x97)] internal MapRangeFlag2 MapRangeFlags2;
    [FieldOffset(0x98)] internal MapRangeFlag3 MapRangeFlags3;
}
