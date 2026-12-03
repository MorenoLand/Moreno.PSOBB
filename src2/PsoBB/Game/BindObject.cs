using PsoBB.Core;
using PsoBB.Quests;

namespace PsoBB.Game;

// Part of MapObjectGlobals (declared in PopUpObject.cs): the parent task the o_bind constructor reads.
public static partial class MapObjectGlobals
{
	/// <summary>Gets or sets the task the <c>o_bind</c> constructor passes to the field object base constructor (<c>0x00ACA350</c>).</summary>
	[OriginalGlobal(0x00ACA350)]
	public static uint FieldObjectParent { get; set; }
}

/// <summary>
/// The <c>o_bind</c> map object whose vtable is <c>0x00B25118</c> (constructor <c>0x00613758</c>, destructor
/// <c>0x0061355C</c>): a field object drawn from the shared <c>bm_o_bind.bml</c> archive (<see cref="Archive"/>) with a
/// second, animated overlay model that is shown until the quest register named by +0xB4 is set, at which point the
/// object hides itself. The object is modelled as raw bytes; <c>this</c> is the first parameter.
/// </summary>
public static partial class BindObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25118;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_o_bind.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C490C;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The collider template table the constructor passes to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C48A0;

	/// <summary>The number of colliders in <see cref="ColliderTable"/>.</summary>
	public const int ColliderCount = 2;

	/// <summary>The offset of the type word.</summary>
	public const int TypeNameOffset = 0x04;

	/// <summary>The offset of the texture list of the base model.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the flags dword whose bit 30 the constructor sets.</summary>
	public const int FlagsOffset = 0x30;

	/// <summary>The offset of the base model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position (three floats).</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the vertical rotation angle.</summary>
	public const int RotationYOffset = 0x60;

	/// <summary>The offset of the spawn parameter dword the constructor copies (clamped at zero) to <see cref="RegisterOffset"/>.</summary>
	public const int SpawnParameterOffset = 0x84;

	/// <summary>The offset of the released flag (<c>1</c>: hidden, the overlay is no longer drawn).</summary>
	public const int ReleasedOffset = 0xB0;

	/// <summary>The offset of the quest register index the update watches.</summary>
	public const int RegisterOffset = 0xB4;

	/// <summary>The offset of the float overlay motion frame.</summary>
	public const int FrameOffset = 0xB8;

	/// <summary>The offset of the float frame count (the motion's frame count minus one).</summary>
	public const int FrameCountOffset = 0xBC;

	/// <summary>The offset of the float frame speed.</summary>
	public const int FrameSpeedOffset = 0xC0;

	/// <summary>The offset of the overlay model.</summary>
	public const int OverlayModelOffset = 0xC4;

	/// <summary>The offset of the overlay texture list.</summary>
	public const int OverlayTexturesOffset = 0xC8;

	/// <summary>The offset of the overlay motion record.</summary>
	public const int MotionOffset = 0xCC;

	/// <summary>The offset of the first draw-check argument (400).</summary>
	public const int DrawCheckFirstOffset = 0xD0;

	/// <summary>The offset of the second draw-check argument (40).</summary>
	public const int DrawCheckSecondOffset = 0xD4;

	/// <summary>Gets or sets the shared <c>bm_o_bind.bml</c> model archive at <c>0x00A8EA70</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8EA70)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C491C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C491C)]
	public static uint TypeName { get; set; } = 0x00A8EA74;

	/// <summary>Gets or sets the first tuning float at <c>0x00A8EA64</c> (set to 1 by <see cref="InitializeParameters"/>).</summary>
	[OriginalGlobal(0x00A8EA64)]
	public static float Parameter1 { get; set; }

	/// <summary>Gets or sets the second tuning float at <c>0x00A8EA68</c> (set to 8 by <see cref="InitializeParameters"/>).</summary>
	[OriginalGlobal(0x00A8EA68)]
	public static float Parameter2 { get; set; }

	/// <summary>Gets or sets the third tuning float at <c>0x00A8EA6C</c> (set to 1.5 by <see cref="InitializeParameters"/>).</summary>
	[OriginalGlobal(0x00A8EA6C)]
	public static float Parameter3 { get; set; }

	/// <summary>
	/// The <c>0x0061355C</c> destructor: stores <see cref="Vtable"/>, removes the object from the field entity table
	/// (<c>0x007B4E84</c>), releases its colliders (<c>0x007B9C8C</c>) and runs the base destructor (<c>0x007B4AEC</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061355C)]
	public static void Destroy(byte[] instance, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		MotionMapObject.Write(instance, 0, Vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBase(instance);
	}

	/// <summary>The <c>0x00613538</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613538)]
	public static void DeletingDestroy(byte[] instance, uint flags, IMotionMapObjectHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x006135C4</c> draw: when vtable slot <c>0x24</c> (given +0xD0 and +0xD4) allows it, pushes the matrix,
	/// translates it to the position, turns it by +0x60, binds the base textures and draws the base model
	/// (<c>0x00831758</c>); unless the object is released, binds the overlay textures and draws the overlay model posed by
	/// its motion at the frame (<c>0x0083BD00</c>) between <c>0x0082DBAC</c> and <c>0x0082DAB0</c>; then pops the matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006135C4)]
	public static void Draw(byte[] instance, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, MotionMapObject.Read(instance, DrawCheckFirstOffset), MotionMapObject.Read(instance, DrawCheckSecondOffset)) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(instance, PositionOffset);
		host.RotateMatrixY(0, MotionMapObject.Read(instance, RotationYOffset));
		host.BindTextures(MotionMapObject.Read(instance, TexturesOffset));
		host.DrawSkinnedModel(MotionMapObject.Read(instance, ModelOffset));
		if (MotionMapObject.Read(instance, ReleasedOffset) != 1)
		{
			host.BindTextures(MotionMapObject.Read(instance, OverlayTexturesOffset));
			host.BeginOverlay();
			host.DrawAnimatedModel(MotionMapObject.Read(instance, OverlayModelOffset), MotionMapObject.Read(instance, MotionOffset),
				MotionMapObject.Read(instance, FrameOffset));
			host.EndOverlay();
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00613644</c> update: nothing while the pause check (<c>0x004F7C84</c>) returns <c>1</c> or the object is
	/// released; otherwise, when quest register +0xB4 of the idle holder (<c>0x00A95AA8</c>, read through
	/// <c>0x006BC260</c>) is set, marks the object released and hides it (<c>0x007B52EC</c> with 0, 1); then advances
	/// the overlay frame (<see cref="AdvanceFrame"/>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the holder global, the holder and its registers.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613644)]
	public static void Update(byte[] instance, INativeMemory memory, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckPause() == 1 || MotionMapObject.Read(instance, ReleasedOffset) == 1)
		{
			return;
		}
		uint holder = memory.ReadUInt32(ResourceHolders.IdleHolderGlobal);
		int register = unchecked((int)MotionMapObject.Read(instance, RegisterOffset));
		if (QuestScriptState.GetHolderRegister(holder, register, memory) != 0)
		{
			MotionMapObject.Write(instance, ReleasedOffset, 1);
			host.Hide(instance, 0, 1);
		}
		AdvanceFrame(instance);
	}

	/// <summary>
	/// The <c>0x00613694</c> frame step: adds the speed (+0xC0) to the overlay frame (+0xB8), wrapping it back by the
	/// frame count (+0xBC) once past it (<see cref="MotionMapObject.StepFrame"/>).
	/// </summary>
	/// <param name="instance">The object.</param>
	[Original(0x00613694)]
	public static void AdvanceFrame(byte[] instance) => MotionMapObject.StepFrame(instance, FrameOffset, FrameCountOffset, FrameSpeedOffset);

	/// <summary>The <c>0x006136C0</c> archive release: when <see cref="Archive"/> is set, deletes it (0x4066A8 with flags 1) and clears it.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x006136C0)]
	public static void ReleaseArchive(IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = Archive;
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		Archive = 0;
	}

	/// <summary>
	/// The <c>0x00613758</c> constructor: runs the base constructor (<c>0x007B4B48</c>) with
	/// <see cref="MapObjectGlobals.FieldObjectParent"/>, stores <see cref="Vtable"/> and <see cref="TypeName"/>, applies
	/// the spawn record (vtable slot <c>0x14</c>, <c>0x007BA33C</c>), clears the released flag, takes the base model and
	/// textures from archive entry 0 and the overlay model, textures and motion from entries 1 and 0
	/// (<c>0x005B8610</c>, <c>0x005B8624</c>, <c>0x005B8638</c> on <see cref="Archive"/>), clears the frame, sets the
	/// frame count to the motion's unsigned frame count (+4) minus one and the speed to 1, sets up the colliders
	/// (<c>0x007B9A88</c>, <c>0x007B999C</c>), registers the field entity (<c>0x007B4F54</c>), sets bit 30 of the flags,
	/// the draw-check arguments to 400 and 40 and the register index to +0x84 clamped at zero. The original returns
	/// <c>this</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">Memory holding the motion record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613758)]
	public static void Construct(byte[] instance, uint spawn, INativeMemory memory, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, MapObjectGlobals.FieldObjectParent);
		MotionMapObject.Write(instance, 0, Vtable);
		MotionMapObject.Write(instance, TypeNameOffset, TypeName);
		host.ApplySpawn(instance, spawn);
		MotionMapObject.Write(instance, ReleasedOffset, 0);
		MotionMapObject.Write(instance, ModelOffset, host.GetArchiveModel(Archive, 0));
		MotionMapObject.Write(instance, TexturesOffset, host.GetArchiveTextures(Archive, 0));
		MotionMapObject.Write(instance, OverlayModelOffset, host.GetArchiveModel(Archive, 1));
		MotionMapObject.Write(instance, OverlayTexturesOffset, host.GetArchiveTextures(Archive, 1));
		uint motion = host.GetArchiveMotion(Archive, 0);
		MotionMapObject.Write(instance, MotionOffset, motion);
		MotionMapObject.Write(instance, FrameOffset, 0);
		MotionMapObject.WriteSingle(instance, FrameCountOffset, (float)((double)memory.ReadUInt32(unchecked(motion + 4)) - 1.0));
		MotionMapObject.WriteSingle(instance, FrameSpeedOffset, 1.0f);
		host.InitializeColliders(instance, ColliderTable, ColliderCount);
		host.UpdateColliders(instance);
		host.RegisterFieldEntity(instance);
		MotionMapObject.Write(instance, FlagsOffset, MotionMapObject.Read(instance, FlagsOffset) | 0x40000000);
		MotionMapObject.WriteSingle(instance, DrawCheckFirstOffset, 400.0f);
		MotionMapObject.WriteSingle(instance, DrawCheckSecondOffset, 40.0f);
		int parameter = unchecked((int)MotionMapObject.Read(instance, SpawnParameterOffset));
		MotionMapObject.Write(instance, RegisterOffset, unchecked((uint)(parameter > 0 ? parameter : 0)));
	}

	/// <summary>The <c>0x006138C0</c> initializer: sets <see cref="Parameter1"/> to 1, <see cref="Parameter2"/> to 8 and <see cref="Parameter3"/> to 1.5.</summary>
	[Original(0x006138C0)]
	public static void InitializeParameters()
	{
		Parameter1 = 1.0f;
		Parameter2 = 8.0f;
		Parameter3 = 1.5f;
	}

	/// <summary>
	/// The <c>0x006138E0</c> archive loader: allocates the 0x440-byte model archive (<c>0x008581C5</c>) and, when that
	/// worked, constructs it from <see cref="ArchiveDescriptor"/> (<c>0x005B7A84</c> with 1, descriptor, 0, 0, 0); stores
	/// the archive, or 0, in <see cref="Archive"/>.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The stored archive (the original's <c>eax</c>).</returns>
	[Original(0x006138E0)]
	public static uint LoadArchive(IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		Archive = archive;
		return archive;
	}
}
