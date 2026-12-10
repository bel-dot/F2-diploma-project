using System;
using System.Runtime.InteropServices;

namespace PcgDda.Contracts.Ipc;

/// <summary>
/// Бітова маска станів та подій гравця за фізичний кадр (2 байти, blittable).
/// Покриває всі метрики AggregatedTelemetryReport без алокацій.
/// </summary>
[Flags]
public enum PlayerStateFlags : ushort
{
    None              = 0,
    IsGrounded        = 1 << 0,
    Jump              = 1 << 1,
    Dash              = 1 << 2,
    Damage            = 1 << 3,
    SegmentClear      = 1 << 4,
    Death             = 1 << 5,
    CoyoteTrigger     = 1 << 6,
    JumpBufferTrigger = 1 << 7,
    CornerCorrection  = 1 << 8
}

/// <summary>
/// Детермінована структура кадру телеметрії (120 Hz, zero-allocation).
/// Загальний розмір: 32 байти (8 + 4 + 16 + 2 + 2 = 32B, вирівняно по 8 байтах).
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public readonly struct PlayerTelemetryFrame
{
    public readonly ulong PhysicsTick;
    public readonly uint CurrentSegmentId;
    public readonly float PositionX;
    public readonly float PositionY;
    public readonly float VelocityX;
    public readonly float VelocityY;
    public readonly PlayerStateFlags StateFlags;

    // Явне вирівнювання до 32 байт для стабільності ABI
    private readonly byte _pad0;
    private readonly byte _pad1;

    public PlayerTelemetryFrame(
        ulong physicsTick,
        uint currentSegmentId,
        float positionX,
        float positionY,
        float velocityX,
        float velocityY,
        PlayerStateFlags stateFlags)
    {
        PhysicsTick = physicsTick;
        CurrentSegmentId = currentSegmentId;
        PositionX = positionX;
        PositionY = positionY;
        VelocityX = velocityX;
        VelocityY = velocityY;
        StateFlags = stateFlags;
        _pad0 = 0;
        _pad1 = 0;
    }
}

/// <summary>
/// Команда розміщення одного тайла у Godot TileMapLayer (16 байт, blittable).
/// Координата GridY вже трансформована у систему Godot (Y-down).
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public readonly struct TilePlacementCommand
{
    public readonly int GridX;
    public readonly int GridY;
    public readonly int SourceId;
    public readonly ushort AtlasX;
    public readonly ushort AtlasY;
}

public enum TelemetryIngestStatus : byte
{
    Ok = 0,
    NonFiniteFloatDetected = 1,
    OutOfOrderTick = 2
}

public enum BatchApplyStatus : byte
{
    Ok = 0,
    SegmentCompleted = 1,
    InvalidSegmentId = 2,
    BufferTooSmall = 3,
    WatchdogFallbackActive = 4,
    InvalidArgument = 5,
    InvalidSegmentHeader = 6,
    InvalidSegmentCrc = 7
}

public interface IRuntimeTelemetrySink
{
    TelemetryIngestStatus PushTelemetry(in PlayerTelemetryFrame frame);
}

public interface ISceneQuantizedBuilder
{
    const int MaxChunksPerFrame = 5;

    BatchApplyStatus FillNextTileBatch(
        uint segmentId,
        Span<TilePlacementCommand> batchBuffer,
        out int commandsWritten);
}