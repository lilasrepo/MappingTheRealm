using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using MappingTheRealm.IO;
using MappingTheRealm.Navigation.Terrain;

namespace MappingTheRealm.Navigation;

internal sealed partial class GameFishingMap(NavigationSession session, TravelUI.WorldTravelUI travel, MapTools tools)
{
    private const float TextureSize = 2048;
    private readonly MapLegend legend = new();
    private readonly RemoteMapPaths remotePaths = new();
    private bool leftDown;
    private readonly HashSet<(int X, int Y)> occupied = [];
    private (uint Territory, uint Map, Vector2 Mouse, FishingFile.Stand Stand)? pressedStand;

    internal void CancelPending()
    {
        pressedStand = null;
        reachability.StopProbe();
        remotePaths.Clear();
    }

    internal void Draw()
    {
        BeginOverlay();
        try { DrawMap(); }
        finally
        {
            ImGui.End();
            remotePaths.EndFrame();
        }
        tools.DrawSelection();
    }

    private static void BeginOverlay()
    {
        ImGuiHelpers.ForceNextWindowMainViewport();
        ImGui.SetNextWindowPos(ImGuiHelpers.MainViewport.Pos);
        ImGui.SetNextWindowSize(ImGuiHelpers.MainViewport.Size);
        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.Begin("##MtrAreaMap", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoDocking |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoBringToFrontOnFocus);
    }

    private unsafe void DrawMap()
    {
        var pressed = pressedStand;
        pressedStand = null;
        var down = Debug.WorldPicker.IsDown(1);
        var justPressed = down && !leftDown;
        var justReleased = !down && leftDown;
        leftDown = down;
        var input = UIInputData.Instance();
        var focused = input != null && input->CursorInputs.IsGameWindowFocused || Debug.WorldPicker.GameFocused;
        tools.BeginFrame(focused);
        var settings = NavigationPreferences.Current.Display;
        if (!settings.ShowReachable || Svc.Objects.LocalPlayer == null || reachability.Expired) reachability.Clear();
        if (!(tools.Enabled || settings.ShowFishingOnGameMap || settings.ShowExploration || settings.ShowPreviewRoute || settings.ShowLiveRoute || settings.ShowReachable) ||
            !AddonHelper.TryGetAddonByName("AreaMap", out AddonAreaMap* addon) ||
            !AddonHelper.IsAddonReady(&addon->AtkUnitBase))
            return;

        // TODO(api13): CS 6966 does not map AddonAreaMap.ComponentMap and the scale/offset fields of AtkComponentMap,
        // so nothing is drawn on the game map.
    }

    internal static Vector2 TextureOrigin(Vector2 clipOrigin, Vector2 uiScale, Vector2 mapSize, Vector2 mapOffset, float zoom) =>
        clipOrigin + (mapSize / 2 - (new Vector2(TextureSize / 2) + mapOffset) * zoom) * uiScale;
}
