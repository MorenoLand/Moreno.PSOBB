using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The Estlla photon blast object (vtable <c>0x00B38418</c>): the trail effect it spawns, its draw, and the tuning and model globals it shares (<c>0x00A904C0</c>, <c>0x00A904CC</c>).
/// </summary>
public static class EstllaBlastTrailObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38418;

	/// <summary>The tuning triplet written by <see cref="InitializeTuning"/>.</summary>
	public const uint TuningGlobal = 0x00A904C0;

	/// <summary>The global holding the model instance.</summary>
	public const uint ModelGlobal = 0x00A904CC;

	/// <summary>The matrix the trail direction is transformed from.</summary>
	public const uint TrailMatrix = 0x00A21740;

	/// <summary>The size of the trail effect the spawn allocates.</summary>
	public const int TrailEffectSize = 0x380;

	/// <summary>
	/// The 0x006807E0 function (thiscall): turns the forward direction (0, 0, 1) by the angle of the entity in the slot at +0x17C, then builds the eight-dword record (position at +0x38, that direction,
	/// 10.0 and the word at +0x150) and constructs a trail effect from it for the object and slot.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006807E0)]
	public static void SpawnTrailEffect(uint instance, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		ushort slot = memory.ReadUInt16(instance + 0x17C);
		uint entity = host.FindEntity(slot);
		uint[] forward = [0, 0, 0x3F800000];
		uint[] direction = new uint[3];
		host.PushMatrixFrom(TrailMatrix);
		if (entity != 0)
			host.RotateMatrixY(0, memory.ReadUInt32(entity + 0x60));
		host.TransformDirection(0, forward, direction);
		host.PopMatrices(1);
		uint[] record =
		[
			memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40),
			direction[0], direction[1], direction[2],
			0x41200000, memory.ReadUInt32(instance + 0x150),
		];
		uint effect = host.Allocate(TrailEffectSize);
		if (effect != 0)
			host.ConstructTrailEffect(effect, record, instance, memory.ReadUInt16(instance + 0x17C));
	}

	/// <summary>
	/// The 0x006808F8 draw (vtable slot 2): with the enable word at +0x19C set, draws the object with the model at 0x00A904CC (texture shift by the signed word at +0x14C) and the color record at +0x180, saving and
	/// restoring the render words at 0x00AF034C..0x00AF037C around the draw.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006808F8)]
	public static void Draw(uint instance, INativeMemory memory, IPhotonBlastObjectHost host) =>
		PhotonBlastObjectSupport.Draw(instance, 0x19C, ModelGlobal, 0x180, memory, host);

	/// <summary>The 0x00680A34 function: writes 1.0, 8.0 and 1.5 to 0x00A904C0, 0x00A904C4 and 0x00A904C8.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00680A34)]
	public static void InitializeTuning(INativeMemory memory) => PhotonBlastObjectSupport.WriteTuning(TuningGlobal, memory);

	/// <summary>
	/// The 0x00680A54 loader: allocates 0x14 bytes and, when that works, constructs a model instance from the model at +0x2C of the record at +0x98 of the record at +0x42C of the object at 0x00A9049C;
	/// stores the instance (or zero) in 0x00A904CC and returns it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The model instance, or zero.</returns>
	[Original(0x00680A54)]
	public static uint LoadModel(INativeMemory memory, IPhotonBlastObjectHost host) => PhotonBlastObjectSupport.LoadModel(ModelGlobal, true, memory, host);
}
