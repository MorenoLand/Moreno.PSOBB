using PsoBB.Game.Tasks;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// A single 44-byte collision primitive entry attached to an entity collider array.
/// </summary>
public sealed class EntityColliderEntry
{
	/// <summary>
	/// Gets or sets the local-space center vector (<c>+0x00..+0x08</c>).
	/// </summary>
	public Vector3 LocalCenter { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x0C</c>.
	/// </summary>
	public uint Field0C { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x10</c>.
	/// </summary>
	public uint Field10 { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x14</c>.
	/// </summary>
	public uint Field14 { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x18</c>.
	/// </summary>
	public uint Field18 { get; set; }

	/// <summary>
	/// Gets or sets the world-space center updated by <see cref="EntityColliderSet"/> (<c>+0x1C..+0x24</c>).
	/// </summary>
	public Vector3 WorldCenter { get; set; }

	/// <summary>
	/// Gets or sets the trailing metadata word at offset <c>+0x28</c>.
	/// </summary>
	public uint Field28 { get; set; }

	/// <summary>
	/// Creates an exact copy of this collider entry.
	/// </summary>
	/// <returns>A cloned <see cref="EntityColliderEntry"/> instance.</returns>
	public EntityColliderEntry Clone() => new()
	{
		LocalCenter = LocalCenter,
		Field0C = Field0C,
		Field10 = Field10,
		Field14 = Field14,
		Field18 = Field18,
		WorldCenter = WorldCenter,
		Field28 = Field28,
	};
}

/// <summary>
/// Entity fields accessed when allocating and updating entity collider volumes.
/// </summary>
public sealed class EntityColliderState
{
	/// <summary>
	/// Gets or sets the entity world position (<c>+0x38</c>).
	/// </summary>
	public Vector3 Position { get; set; }

	/// <summary>
	/// Gets or sets the entity Y-axis facing angle in 16-bit turn units (<c>+0x60</c>).
	/// </summary>
	public int RotationY { get; set; }

	/// <summary>
	/// Gets or sets the per-collider runtime handle array (<c>+0x9C</c>).
	/// </summary>
	public uint[]? RuntimeHandles { get; set; }

	/// <summary>
	/// Gets or sets the collider primitive array (<c>+0xA4</c>).
	/// </summary>
	public EntityColliderEntry[]? Entries { get; set; }

	/// <summary>
	/// Gets or sets the active collider entry count (<c>+0xA8</c>).
	/// </summary>
	public int EntryCount { get; set; }

	/// <summary>
	/// Gets or sets the optional task node whose ancestor destruction flags gate collider updates.
	/// </summary>
	public GameTask? OwnerTask { get; set; }
}

/// <summary>
/// Allocates and transforms entity collider volumes into world space (<c>0x007B999C</c>, <c>0x007B9A88</c>).
/// </summary>
public static class EntityColliderSet
{
	/// <summary>
	/// Updates the world-space center of every collider entry attached to <paramref name="state"/>
	/// when the entity is active and unqueued for destruction.
	/// </summary>
	/// <param name="state">The entity collider state to transform.</param>
	[Original(0x007B999C)]
	public static void UpdateWorldCenters(EntityColliderState? state)
	{
		if (state is null || state.Entries is null || !(state.OwnerTask?.AllParentsUnqueuedForDestruction() ?? true))
			return;

		TransformEntriesCore(state);
	}

	/// <summary>
	/// Lazily allocates and copies template collider entries onto <paramref name="state"/>, updates
	/// their world-space centers, and ensures the runtime handle table is initialized.
	/// </summary>
	/// <param name="state">The target entity collider state.</param>
	/// <param name="templateEntries">The static template collider definitions to copy on first initialization.</param>
	/// <returns>The initialized collider entry array on <paramref name="state"/>.</returns>
	[Original(0x007B9A88)]
	public static EntityColliderEntry[] InitializeAndUpdate(
		EntityColliderState state,
		ReadOnlySpan<EntityColliderEntry> templateEntries)
	{
		if (state.Entries is null)
		{
			state.EntryCount = templateEntries.Length;
			EntityColliderEntry[] entries = new EntityColliderEntry[templateEntries.Length];
			for (int i = 0; i < templateEntries.Length; i++)
				entries[i] = templateEntries[i].Clone();
			state.Entries = entries;

			if (state.OwnerTask?.AllParentsUnqueuedForDestruction() ?? true)
				TransformEntriesCore(state);
		}

		if (state.RuntimeHandles is null)
			state.RuntimeHandles = new uint[state.EntryCount];

		return state.Entries;
	}

	private static void TransformEntriesCore(EntityColliderState state)
	{
		Matrix4x4 rotation = Matrix4x4.Identity.RotateY(state.RotationY);
		int count = state.EntryCount;
		EntityColliderEntry[] entries = state.Entries!;
		for (int i = 0; i < count; i++)
		{
			EntityColliderEntry entry = entries[i];
			Vector3 rotated = rotation.TransformDirection(entry.LocalCenter);
			entry.WorldCenter = Vector3.Add(rotated, state.Position);
		}
	}
}
