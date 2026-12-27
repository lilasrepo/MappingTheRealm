using System;
using System.Collections.Generic;
using System.Numerics;

namespace MappingTheRealm.Navigation.NavVolume;

public class PathfindLoopException(ulong from, ulong to, Vector3 fromP, Vector3 toP) : Exception {
    public ulong FromVoxel { get; } = from;
    public ulong ToVoxel { get; } = to;
    public Vector3 FromPos { get; } = fromP;
    public Vector3 ToPos { get; } = toP;

    public override string Message => $"An infinite loop occurred during the pathfind operation. (from={FromVoxel:X} / {FromPos}, to={ToVoxel:X} / {ToPos})";
}

public static class VoxelSearch
{
    internal const float ApproachInset = .1f;

    public static IEnumerable<(ulong index, bool empty)> EnumerateLeafVoxels(VoxelMap volume, Vector3 center, Vector3 halfExtent)
        => volume.RootTile.EnumerateLeafVoxels(center - halfExtent, center + halfExtent);

    public static Vector3 FindClosestVoxelPoint(VoxelMap volume, ulong index, Vector3 p, float eps = ApproachInset)
    {
        var (min, max) = volume.VoxelBounds(index, eps);
        return Vector3.Clamp(p, min, max);
    }

    internal static Vector3? SwimGoal(VoxelMap volume, Vector3 target, Func<Vector3, bool> divable)
    {
        if (VectorCompat.LessThanAny(target, volume.RootTile.BoundsMin) ||
            VectorCompat.GreaterThanOrEqualAny(target, volume.RootTile.BoundsMax) || !divable(target))
            return null;
        return OpenPointInSphere(volume, target, 1f, divable);
    }

    internal static Vector3? OpenPointInSphere(VoxelMap volume, Vector3 center, float radius, Func<Vector3, bool> allowed)
    {
        if (volume.FindLeafVoxel(center).empty && allowed(center)) return center;
        Vector3? best = null;
        var limit = radius * radius;
        foreach (var (index, empty) in EnumerateLeafVoxels(volume, center, new(radius)))
        {
            if (!empty) continue;
            var point = FindClosestVoxelPoint(volume, index, center);
            var distance = Vector3.DistanceSquared(point, center);
            if (distance > limit || !allowed(point)) continue;
            best = point;
            limit = distance;
        }
        return best;
    }

    public static ulong FindNearestEmptyVoxel(VoxelMap volume, Vector3 center, Vector3 halfExtent)
    {
        var (origin, clear) = volume.FindLeafVoxel(center);
        if (clear)
            return origin;

        var search = new EmptyCellSearch(center, center - halfExtent, center + halfExtent);
        search.Scan(volume.RootTile, VoxelMap.InvalidVoxel);
        return search.Nearest;
    }

    private struct EmptyCellSearch(Vector3 center, Vector3 min, Vector3 max)
    {
        private float _best = float.MaxValue;
        public ulong Nearest { get; private set; } = VoxelMap.InvalidVoxel;

        public void Scan(VoxelMap.Tile tile, ulong prefix)
        {
            var grid = tile.LevelDesc;
            foreach (ushort slot in new VoxelMap.CellWindow(grid, tile.BoundsMin, min, max))
            {
                ushort code = tile.CellCode(slot);
                if (code == ushort.MaxValue)
                    continue;

                var address = VoxelMap.EncodeSubIndex(prefix, slot, tile.Level);
                if (!VoxelMap.IsBranch(code))
                    Consider(address, grid.Bounds(tile.BoundsMin, grid.IndexToVoxel(slot)));
                else if (tile.HasBricks)
                {
                    var origin = grid.Bounds(tile.BoundsMin, grid.IndexToVoxel(slot)).min;
                    ScanBrick(tile.Owner, address, origin, tile.Brick(code & VoxelMap.VoxelIdMask));
                }
                else
                    Scan(tile.Child(code & VoxelMap.VoxelIdMask), address);

                if (_best == 0)
                    return;
            }
        }

        private void ScanBrick(VoxelMap map, ulong address, Vector3 origin, ulong solid)
        {
            var grid = map.Levels[map.BrickLevel];
            var last = (grid.NumCellsX - 1, grid.NumCellsY - 1, grid.NumCellsZ - 1);
            if (Cost(grid.Bounds(origin, default).min, grid.Bounds(origin, last).max) >= _best)
                return;
            foreach (ushort bit in new VoxelMap.CellWindow(grid, origin, min, max))
            {
                if ((solid & (1UL << bit)) != 0)
                    continue;
                Consider(VoxelMap.EncodeSubIndex(address, bit, map.BrickLevel), grid.Bounds(origin, grid.IndexToVoxel(bit)));
                if (_best == 0)
                    return;
            }
        }

        private void Consider(ulong id, (Vector3 min, Vector3 max) bounds)
        {
            var cost = Cost(bounds.min, bounds.max);
            if (cost < _best)
                (_best, Nearest) = (cost, id);
        }

        private readonly float Cost(Vector3 low, Vector3 high)
        {
            var offset = Vector3.Clamp(center, low, high) - center;
            var cost = offset.LengthSquared();
            if (offset.X != 0 || offset.Z != 0)
                cost += 100;
            if (offset.Y < 0)
                cost += 400;
            return cost;
        }
    }

    public static IEnumerable<(ulong voxel, float t, bool empty)> EnumerateVoxelsInLine(VoxelMap volume, ulong fromVoxel, ulong toVoxel, Vector3 fromPos, Vector3 toPos)
    {
        var ray = new FlightRay(volume, fromVoxel, toVoxel, fromPos, toPos);
        while (ray.Advance(out var entered))
            yield return entered;
    }

    public static bool LineOfSight(VoxelMap volume, ulong fromVoxel, ulong toVoxel, Vector3 fromPos, Vector3 toPos)
    {
        if (fromVoxel == toVoxel)
            return true;
        var ray = new FlightRay(volume, fromVoxel, toVoxel, fromPos, toPos);
        while (ray.Advance(out var entered))
            if (!entered.empty)
                return false;
        return true;
    }

    internal struct FlightRay
    {
        private readonly VoxelMap.Tile _root;
        private readonly ulong _start, _end;
        private readonly Vector3 _origin, _target, _delta, _step, _inset;
        private Vector3 _low, _high;
        private ulong _cell;
        private float _fraction;
        private int _remaining;

        public FlightRay(VoxelMap volume, ulong start, ulong end, Vector3 origin, Vector3 target)
        {
            _root = volume.RootTile;
            _cell = _start = start;
            _end = end;
            _origin = origin;
            _target = target;
            _delta = target - origin;
            _step = volume.Levels[^1].CellSize * .5f;
            _inset = _step * .01f;
            (_low, _high) = volume.VoxelBounds(start, 0);
            var span = Vector3.Abs(_delta / _step);
            _remaining = 16 + 2 * (int)(span.X + span.Y + span.Z);
        }

        public bool Advance(out (ulong voxel, float t, bool empty) entered)
        {
            if (_cell == _end)
            {
                entered = default;
                return false;
            }
            if (--_remaining < 0)
                throw Stalled();

            var point = NextPoint();
            var (id, clear) = _root.FindLeafVoxel(point, true, out _low, out _high);
            if (id == _cell)
                throw Stalled();
            _cell = id;
            entered = (id, _fraction, clear);
            return true;
        }

        private Vector3 NextPoint()
        {
            var forward = VectorCompat.GreaterThan(_delta, Vector3.Zero);
            var face = VectorCompat.ConditionalSelect(forward, _high, _low);
            var parallel = VectorCompat.Equals(_delta, Vector3.Zero);
            var divisor = VectorCompat.ConditionalSelect(parallel, Vector3.One, _delta);
            var crossing = VectorCompat.ConditionalSelect(parallel, new Vector3(float.MaxValue), (face - _origin) / divisor);
            if (VectorCompat.EqualsAll(crossing, crossing))
            {
                float nearest = VectorCompat.MinNative(VectorCompat.MinNative(crossing.X, crossing.Y), VectorCompat.MinNative(crossing.Z, 1));
                if (nearest > _fraction) _fraction = nearest;
            }
            else
                _fraction = Math.Max(_fraction, Math.Min(Math.Min(crossing.X, crossing.Y), Math.Min(crossing.Z, 1)));
            if (_fraction >= 1)
                return _target;

            var sample = _origin + _fraction * _delta;
            var lower = _low + _inset;
            var upper = _high - _inset;
            var point = VectorCompat.EqualsAll(sample, sample) && VectorCompat.EqualsAll(lower, lower) && VectorCompat.EqualsAll(upper, upper)
                ? Vector3.ClampNative(sample, lower, upper)
                : Vector3.Clamp(sample, lower, upper);
            var tied = VectorCompat.LessThanOrEqual(crossing, new Vector3(_fraction + 1e-5f));
            var beyond = VectorCompat.ConditionalSelect(forward, _high + _step, _low - _step);
            return VectorCompat.ConditionalSelect(tied, beyond, point);
        }

        private readonly PathfindLoopException Stalled() => new(_start, _end, _origin, _target);
    }
}
