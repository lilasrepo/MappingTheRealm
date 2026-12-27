using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace MappingTheRealm;

// porting-note: Vector3 has these comparisons from .NET 10 on.
public static class VectorCompat
{
    private const uint Xyz = 0b111;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool GreaterThanOrEqualAll(Vector3 left, Vector3 right) =>
        (Vector128.GreaterThanOrEqual(left.AsVector128(), right.AsVector128()).ExtractMostSignificantBits() & Xyz) == Xyz;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool LessThanOrEqualAll(Vector3 left, Vector3 right) =>
        (Vector128.LessThanOrEqual(left.AsVector128(), right.AsVector128()).ExtractMostSignificantBits() & Xyz) == Xyz;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool LessThanAll(Vector3 left, Vector3 right) =>
        (Vector128.LessThan(left.AsVector128(), right.AsVector128()).ExtractMostSignificantBits() & Xyz) == Xyz;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool LessThanAny(Vector3 left, Vector3 right) =>
        (Vector128.LessThan(left.AsVector128(), right.AsVector128()).ExtractMostSignificantBits() & Xyz) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool GreaterThanOrEqualAny(Vector3 left, Vector3 right) =>
        (Vector128.GreaterThanOrEqual(left.AsVector128(), right.AsVector128()).ExtractMostSignificantBits() & Xyz) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool EqualsAll(Vector3 left, Vector3 right) => left == right;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 GreaterThan(Vector3 left, Vector3 right) =>
        Vector128.GreaterThan(left.AsVector128(), right.AsVector128()).AsVector3();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 LessThanOrEqual(Vector3 left, Vector3 right) =>
        Vector128.LessThanOrEqual(left.AsVector128(), right.AsVector128()).AsVector3();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 Equals(Vector3 left, Vector3 right) =>
        Vector128.Equals(left.AsVector128(), right.AsVector128()).AsVector3();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 ConditionalSelect(Vector3 condition, Vector3 left, Vector3 right) =>
        Vector128.ConditionalSelect(condition.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector3();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float MinNative(float left, float right) => left < right ? left : right;
}
