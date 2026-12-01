using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Rendering;
using PsoBB.Scenes;

namespace PsoBB.Enemy;

/// <summary>
/// The talking NPC base object whose vtable is <c>0x00B1DE00</c> (constructor <c>0x00606C28</c>, destructor
/// <c>0x00606190</c>), the base of <see cref="NpcBase"/>, <see cref="NpcBodyB1FC40"/>, <see cref="NpcB215C0"/> and
/// <see cref="NpcBodyB22960"/>: its constructor and its shared tail, the mode steps, update, visibility check, draw, the
/// talk start and target lookup, and its unit's town motion release. The object is modelled as raw bytes; <c>this</c>
/// is the first parameter.
/// </summary>
public static partial class TalkNpcObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1DE00;

	/// <summary>The body shape record the constructor tail passes to <c>0x00771160</c>.</summary>
	public const uint BodyShapeRecord = 0x009C3E8C;

	/// <summary>The parameter record the constructor tail stores at <see cref="ParameterRecordOffset"/>.</summary>
	public const uint ParameterRecord = 0x009C3EB0;

	/// <summary>The collider table the constructor tail passes to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C3ECC;

	/// <summary>The global holding the task whose direct child is moved by the constructor.</summary>
	public const uint ReparentAnchorGlobal = 0x00ACA360;

	/// <summary>The global holding the task that child is moved under.</summary>
	public const uint ReparentTargetGlobal = 0x00ACA358;

	/// <summary>The matrix the approach step pushes before rotating (<c>0x00A21740</c>).</summary>
	public const uint ApproachMatrix = 0x00A21740;

	/// <summary>Address of the format string <c>"TALK"</c> the talk trace prints.</summary>
	public const uint TalkFormat = 0x0092F160;

	/// <summary>Address of the "display on flag" trace format.</summary>
	public const uint DisplayOnFormat = 0x0092F168;

	/// <summary>Address of the "display off flag" trace format.</summary>
	public const uint DisplayOffFormat = 0x0092F184;

	/// <summary>Address of the "object number" trace format.</summary>
	public const uint ObjectNumberFormat = 0x0092F1A0;

	/// <summary>Address of the "message label" trace format.</summary>
	public const uint MessageLabelFormat = 0x0092F1B8;

	/// <summary>The offset of the parent task pointer (TObject).</summary>
	public const int ParentOffset = 0x14;

	/// <summary>The offset of the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the flags dword the constructor sets to <c>0x44000000</c> and the update masks.</summary>
	public const int FlagsOffset = 0x30;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position (three floats).</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the approach offset vector added after the rotation.</summary>
	public const int ApproachOffsetOffset = 0x50;

	/// <summary>The offset of the vertical rotation angle.</summary>
	public const int RotationYOffset = 0x60;

	/// <summary>The offset of the 12-byte copy of the body center.</summary>
	public const int CenterCopyOffset = 0x74;

	/// <summary>The offset of the talk partner id word.</summary>
	public const int PartnerIdOffset = 0x94;

	/// <summary>The offset of the dword the constructor sets to <c>2</c>.</summary>
	public const int KindOffset = 0x98;

	/// <summary>The offset of the pointer to the other actor record (radius at +0xC, flags at +0x18).</summary>
	public const int OtherRecordOffset = 0xA4;

	/// <summary>The offset of the home position (three floats).</summary>
	public const int HomePositionOffset = 0x2A4;

	/// <summary>The offset of the mode 3 tick counter.</summary>
	public const int CounterOffset = 0x2B0;

	/// <summary>The offset of the body center (three floats).</summary>
	public const int CenterOffset = 0x300;

	/// <summary>The offset of the dword the approach step clears with <see cref="ApproachClearBOffset"/>.</summary>
	public const int ApproachClearAOffset = 0x30C;

	/// <summary>The offset of the second dword the approach step clears.</summary>
	public const int ApproachClearBOffset = 0x314;

	/// <summary>The offset of the signed behaviour mode word.</summary>
	public const int ModeOffset = 0x32E;

	/// <summary>The offset of the signed mode-step word.</summary>
	public const int StepOffset = 0x330;

	/// <summary>The offset of the talk target id word.</summary>
	public const int TargetIdOffset = 0x340;

	/// <summary>The offset of the parameter record pointer (dword at +0, float radius at +4, dword at +8).</summary>
	public const int ParameterRecordOffset = 0x358;

	/// <summary>The offset of the float scale of the approach vector.</summary>
	public const int ApproachScaleOffset = 0x35C;

	/// <summary>The offset of the float "display on" flag number (X).</summary>
	public const int DisplayOnSourceOffset = 0x360;

	/// <summary>The offset of the float "display off" flag number (Y).</summary>
	public const int DisplayOffSourceOffset = 0x364;

	/// <summary>The offset of the float object number.</summary>
	public const int ObjectNumberSourceOffset = 0x368;

	/// <summary>The offset of the float message label.</summary>
	public const int MessageLabelSourceOffset = 0x36C;

	/// <summary>The offset of the copy of the rotation angle made by <see cref="RefreshLabels"/>.</summary>
	public const int RotationCopyOffset = 0x38C;

	/// <summary>The offset of the dword the constructor clears.</summary>
	public const int ClearedOffset = 0x390;

	/// <summary>The offset of the flag set when a flag number was moved back by 1000.</summary>
	public const int WrappedOffset = 0x394;

	/// <summary>The offset of the visible flag (the object is drawn only when it is <c>1</c>).</summary>
	public const int VisibleOffset = 0x398;

	/// <summary>The offset of the flag that picks the plain model draw (<c>0x0082E1E8</c>).</summary>
	public const int PlainModelOffset = 0x39C;

	/// <summary>The offset of the first argument of the vtable slot <c>0x24</c> draw check.</summary>
	public const int DrawCheckFirstOffset = 0x3A0;

	/// <summary>The offset of the second argument of the vtable slot <c>0x24</c> draw check.</summary>
	public const int DrawCheckSecondOffset = 0x3A4;

	/// <summary>The offset of the integer "display on" flag number.</summary>
	public const int DisplayOnFlagOffset = 0x3A8;

	/// <summary>The offset of the integer "display off" flag number.</summary>
	public const int DisplayOffFlagOffset = 0x3AC;

	/// <summary>The offset of the integer message label.</summary>
	public const int MessageLabelOffset = 0x3B0;

	/// <summary>The offset of the integer object number.</summary>
	public const int ObjectNumberOffset = 0x3B4;

	/// <summary>Gets or sets the type-table word at <c>0x009C3E88</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C3E88)]
	public static uint TypeName { get; set; } = 0x00A8E4C8;

	/// <summary>Gets or sets the loaded town motion file (<c>PlyMotionNpcTown.cpt</c>) at <c>0x00A8E4C4</c>.</summary>
	[OriginalGlobal(0x00A8E4C4)]
	public static uint TownMotion { get; set; }

	/// <summary>
	/// The <c>0x00606190</c> destructor: stores <see cref="Vtable"/>, releases the colliders (<c>0x007B9C8C</c>) and runs
	/// the base destructor (<c>0x0078638C</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606190)]
	public static void Destroy(byte[] instance, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, Vtable);
		host.ReleaseColliders(instance);
		host.DestroyBase(instance);
	}

	/// <summary>The <c>0x0060616C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060616C)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITalkNpcObjectHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The <c>0x00606C28</c> constructor: runs the base constructor (<c>0x007865E8</c>), stores <see cref="Vtable"/>,
	/// clears +0x390, stores <see cref="TypeName"/> at +4 and sets the visible flag; sets +0x39C when the area id
	/// (<c>0x00807AC0</c>) is 15; clears the mode, sets the flags at +0x30 to <c>0x44000000</c>; converts the float
	/// flag numbers, label and object number to integers (truncating; a "display on" number of 1000 or more and a
	/// "display off" number that is not below 1000 are moved back by 1000 and set the wrapped flag); sets the draw
	/// check values to 400 and 20, clears +0x3B8/+0x3BC and stores 2 at +0x98. When
	/// <see cref="ChallengeModeManager.EpisodeModeFlag"/> is 2, walks the parent chain from the object and moves the
	/// node whose parent is the task at <see cref="ReparentAnchorGlobal"/> under the task at
	/// <see cref="ReparentTargetGlobal"/> (<c>0x008172D4</c>). The original returns the object.
	/// </summary>
	/// <param name="instance">The object (at least 0x3C0 bytes).</param>
	/// <param name="address">The object's native address (the node passed when the object itself is moved).</param>
	/// <param name="baseArgument">The stack argument, passed to the base constructor.</param>
	/// <param name="memory">Memory holding the parent chain and the two task globals.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606C28)]
	public static void Construct(byte[] instance, uint address, uint baseArgument, INativeMemory memory, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArgument);
		Write(instance, 0, Vtable);
		Write(instance, ClearedOffset, 0);
		Write(instance, 4, TypeName);
		Write(instance, VisibleOffset, 1);
		Write(instance, PlainModelOffset, host.GetAreaId() == 0xF ? 1u : 0u);
		BinaryPrimitives.WriteInt16LittleEndian(instance.AsSpan(ModeOffset), 0);
		Write(instance, FlagsOffset, 0x44000000);
		float on = ReadSingle(instance, DisplayOnSourceOffset);
		uint wrapped = 0;
		if (on >= 1000.0f)
		{
			WriteInt(instance, DisplayOnFlagOffset, FloatingPointMath.TruncateToInt32((double)on + -1000.0));
			wrapped = 1;
		}
		else
		{
			WriteInt(instance, DisplayOnFlagOffset, FloatingPointMath.TruncateToInt32(on));
		}
		ConvertTail(instance, wrapped);
		Write(instance, DrawCheckFirstOffset, 0x43C80000);
		Write(instance, 0x3B8, 0);
		Write(instance, 0x3BC, 0);
		Write(instance, DrawCheckSecondOffset, 0x41A00000);
		Write(instance, KindOffset, 2);
		if (ChallengeModeManager.EpisodeModeFlag != 2)
			return;
		uint parent = Read(instance, ParentOffset);
		uint node = address;
		if (parent == 0)
			return;
		uint anchor = memory.ReadUInt32(ReparentAnchorGlobal);
		while (parent != anchor)
		{
			node = parent;
			parent = memory.ReadUInt32(unchecked(parent + ParentOffset));
			if (parent == 0)
				return;
		}
		host.SetParent(node, memory.ReadUInt32(ReparentTargetGlobal));
	}

	/// <summary>
	/// The constructor tail <c>0x00606BC8</c> run by the derived constructors: applies <see cref="BodyShapeRecord"/>
	/// (<c>0x00771160</c>), stores <see cref="ParameterRecord"/> at +0x358, initializes the colliders from
	/// <see cref="ColliderTable"/> (<c>0x007B9A88</c>, 1), registers the field entity (<c>0x007B4F54</c>), updates the body
	/// center (<c>0x0078730C</c>), copies it to +0x74 and runs vtable slot <c>0x164</c> with <c>(0, 1)</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606BC8)]
	public static void FinishConstruct(byte[] instance, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ApplyBodyShape(instance, BodyShapeRecord);
		Write(instance, ParameterRecordOffset, ParameterRecord);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterFieldEntity(instance);
		host.UpdateBodyCenter(instance);
		instance.AsSpan(CenterOffset, 12).CopyTo(instance.AsSpan(CenterCopyOffset));
		host.UpdateLevel(instance, 0, 1);
	}

	/// <summary>
	/// The turning step <c>0x006061EC</c>: in step 0, moves to step 2 and calls vtable slot <c>0x168</c> with 1 when the
	/// rotation (+0x60) differs from its target (+0x38C), else to step 1 with 0; in step 2, turns the rotation toward
	/// the target by at most the dword at +8 of the parameter record (<see cref="Angle.StepTowards"/>, stored
	/// zero-extended) while they differ, else moves to step 1 and calls slot <c>0x168</c> with 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the parameter record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006061EC)]
	public static void TurnStep(byte[] instance, INativeMemory memory, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short step = BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(StepOffset));
		uint current = Read(instance, RotationYOffset);
		uint target = Read(instance, RotationCopyOffset);
		if (step == 0)
		{
			if (current != target)
			{
				SetStep(instance, 2);
				host.ModeChanged(instance, 1);
			}
			else
			{
				SetStep(instance, 1);
				host.ModeChanged(instance, 0);
			}
		}
		else if (step == 2)
		{
			if (current != target)
			{
				int maximum = unchecked((int)memory.ReadUInt32(unchecked(Read(instance, ParameterRecordOffset) + 8)));
				Write(instance, RotationYOffset, Angle.StepTowards(unchecked((ushort)current), unchecked((ushort)target), maximum));
			}
			else
			{
				SetStep(instance, 1);
				host.ModeChanged(instance, 0);
			}
		}
	}

	/// <summary>
	/// The approach step <c>0x00606280</c>. Step 0: takes the facing value (<c>0x007751B0</c>), converts it to an angle
	/// (<c>facing * 360 * 65536 / 360</c>, truncated), pushes <see cref="ApproachMatrix"/>, rotates by the angle,
	/// transforms <c>(0, 0, 1)</c>, pops, scales X and Z by +0x35C, adds the vector at +0x50 and, when that point lies
	/// more than 10 units (horizontally) from the position, walks to it (<c>0x00771C8C</c>), clears +0x30C/+0x314 and
	/// moves to step 1 with slot <c>0x168</c>(1). Step 1: runs <c>0x00772358</c>, slots <c>0x48</c> and <c>0x4C</c>,
	/// slot <c>0x170</c> when the motion is at frame 1 or 15 (<c>0x007AAA30</c>), and moves to step 3 with slot
	/// <c>0x168</c>(0) when the squared sum of both radii exceeds the squared horizontal distance from home to the body
	/// center or the other actor's flags have a bit of <c>0x380000</c>. Step 3: counts +0x2B0 up and returns to step 0
	/// (clearing it) once it passes 120. Every step ends with <c>0x007B6880</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the parameter record and the other actor record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606280)]
	public static void ApproachStep(byte[] instance, INativeMemory memory, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short step = BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(StepOffset));
		if (step == 0)
		{
			float facing = host.GetFacing(instance);
			int angle = FloatingPointMath.TruncateToInt32((double)facing * 360.0 * 65536.0 / 360.0);
			host.PushMatrix(ApproachMatrix);
			host.RotateMatrixY(0, unchecked((uint)angle));
			(float x, float y, float z) = host.TransformVector(0, 0.0f, 0.0f, 1.0f);
			host.PopMatrix();
			float scale = ReadSingle(instance, ApproachScaleOffset);
			x *= scale;
			z *= scale;
			x += ReadSingle(instance, ApproachOffsetOffset);
			y += ReadSingle(instance, ApproachOffsetOffset + 4);
			z += ReadSingle(instance, ApproachOffsetOffset + 8);
			Vector3 point = new(x, y, z);
			if (point.PlanarDistanceSquared(ReadVector(instance, PositionOffset)) > 100.0)
			{
				host.WalkTo(instance, x, y, z, 0);
				Write(instance, ApproachClearBOffset, 0);
				SetStep(instance, 1);
				Write(instance, ApproachClearAOffset, 0);
				host.ModeChanged(instance, 1);
			}
		}
		else if (step == 1)
		{
			host.Locomote(instance, memory.ReadUInt32(unchecked(Read(instance, ParameterRecordOffset) + 8)));
			host.Slot48(instance, memory.ReadUInt32(unchecked(Read(instance, ParameterRecordOffset) + 4)), Read(instance, RotationYOffset));
			host.Slot4C(instance);
			if (host.IsMotionFrame(instance, 1.0f) != 0 || host.IsMotionFrame(instance, 15.0f) != 0)
				host.Slot170(instance);
			double distance = ReadVector(instance, HomePositionOffset).PlanarDistanceSquared(ReadVector(instance, CenterOffset));
			uint other = Read(instance, OtherRecordOffset);
			double reach = (double)ReadSingle(memory, unchecked(Read(instance, ParameterRecordOffset) + 4)) + ReadSingle(memory, unchecked(other + 0xC));
			if (reach * reach > distance || (memory.ReadUInt32(unchecked(other + 0x18)) & 0x380000) != 0)
			{
				SetStep(instance, 3);
				host.ModeChanged(instance, 0);
			}
		}
		else if (step == 3)
		{
			int counter = unchecked(ReadInt(instance, CounterOffset) + 1);
			if (counter > 0x78)
			{
				SetStep(instance, 0);
				WriteInt(instance, CounterOffset, 0);
			}
			else
			{
				WriteInt(instance, CounterOffset, counter);
			}
		}
		host.FinishStep(instance);
	}

	/// <summary>
	/// The talk trace <c>0x00606B9C</c>: when the partner id word at +0x94 is not <c>0xFFFF</c> and names a player
	/// (<c>0x0068D5A8</c>), prints <see cref="TalkFormat"/> on trace line <c>0x1A0020</c> (<c>0x0061CDB0</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606B9C)]
	public static void TraceTalk(byte[] instance, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		ushort partner = BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(PartnerIdOffset));
		if (partner == 0xFFFF || host.FindPlayer(partner) == 0)
			return;
		host.Trace(0x1A0020, TalkFormat, []);
	}

	/// <summary>
	/// The update <c>0x00606E34</c>: runs <see cref="UpdateVisibility"/>, the mode's vtable slot (<c>0x154</c>,
	/// <c>0x158</c>, <c>0x15C</c> or <c>0x160</c> for modes 0 to 3), <c>0x007AA094</c> and the body center update
	/// (<c>0x0078730C</c>), copies the center to +0x74, shows the label (<c>0x006946A8</c> with -1) when the message
	/// label is positive and <c>0x006DC358</c> returns 0, masks the flags at +0x30 with <c>0xFFFFE4C0</c>, and sends the
	/// position and rotation (<c>0x008056B0</c>) when the object is visible and <c>0x00807D60</c> returns non-zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the quest flag holder globals.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606E34)]
	public static void Update(byte[] instance, INativeMemory memory, ITalkNpcObjectHost host)
	{
		UpdateVisibility(instance, memory, host);
		short mode = BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(ModeOffset));
		if (mode >= 0 && mode <= 3)
			host.RunModeSlot(instance, 0x154 + 4 * mode);
		host.UpdateMotion(instance);
		host.UpdateBodyCenter(instance);
		instance.AsSpan(CenterOffset, 12).CopyTo(instance.AsSpan(CenterCopyOffset));
		if (ReadInt(instance, MessageLabelOffset) > 0 && host.IsLabelSuppressed() == 0)
			host.ShowLabel(instance, -1);
		uint visible = Read(instance, VisibleOffset);
		Write(instance, FlagsOffset, Read(instance, FlagsOffset) & 0xFFFFE4C0);
		if (visible != 0 && host.IsSyncActive() != 0)
			host.SendPosition(instance, PositionOffset, -1, BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(RotationYOffset)), 2, 0);
	}

	/// <summary>
	/// The visibility check <c>0x00606F10</c>: with neither flag number positive the object is shown
	/// (<c>0x007B52C4</c> with <c>(0, 1)</c>, visible flag 1). Otherwise the flags are looked up (<c>0x006BC260</c>) in
	/// the idle (<c>0x00A95AA8</c>) or, with the wrapped flag, active (<c>0x00A95AA4</c>) holder: a positive "display on"
	/// number shows the object when set and hides it (<c>0x007B52EC</c>, visible flag 0) when not, then a positive
	/// "display off" number that is set hides it.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the two holder globals.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606F10)]
	public static void UpdateVisibility(byte[] instance, INativeMemory memory, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int on = ReadInt(instance, DisplayOnFlagOffset);
		if (on <= 0 && ReadInt(instance, DisplayOffFlagOffset) <= 0)
		{
			Write(instance, VisibleOffset, 1);
			host.Show(instance, 0, 1);
			return;
		}
		uint holder = memory.ReadUInt32(Read(instance, WrappedOffset) == 0 ? ResourceHolders.IdleHolderGlobal : ResourceHolders.ActiveHolderGlobal);
		if (on > 0)
		{
			if (host.CheckQuestFlag(holder, on) != 0)
			{
				Write(instance, VisibleOffset, 1);
				host.Show(instance, 0, 1);
			}
			else
			{
				Write(instance, VisibleOffset, 0);
				host.Hide(instance, 0, 1);
			}
		}
		int off = ReadInt(instance, DisplayOffFlagOffset);
		if (off > 0 && host.CheckQuestFlag(holder, off) != 0)
		{
			Write(instance, VisibleOffset, 0);
			host.Hide(instance, 0, 1);
		}
	}

	/// <summary>
	/// The draw <c>0x00606FC8</c>: when vtable slot <c>0x24</c> (given +0x3A0 and +0x3A4) returns non-zero and the object
	/// is visible (+0x398 is 1), runs <c>0x00794548</c>, sets bit 0 of <see cref="NinjaMaterialState.LightingModeFlags"/>,
	/// binds the textures, pushes the matrix, translates by the position, rotates by +0x60, draws the model between
	/// <c>0x0082FA9C</c> and <c>0x0082FAAC</c> (the plain model at +0x34 through <c>0x0082E1E8</c> when +0x39C is set,
	/// else <c>0x007AA668</c>), pops the matrix, clears bit 0 again and runs <c>0x00794750</c> and the post-draw step
	/// with <c>(0, 0)</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00606FC8)]
	public static void Draw(byte[] instance, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, Read(instance, DrawCheckFirstOffset), Read(instance, DrawCheckSecondOffset)) == 0 || Read(instance, VisibleOffset) != 1)
			return;
		host.BeginDraw(instance);
		NinjaMaterialState.LightingModeFlags |= 1;
		host.BindTextures(Read(instance, TexturesOffset));
		host.PushMatrix(0);
		host.TranslateMatrix(0, instance, PositionOffset);
		host.RotateMatrixY(0, Read(instance, RotationYOffset));
		host.BeginModelDraw();
		if (Read(instance, PlainModelOffset) != 0)
			host.DrawPlainModel(Read(instance, ModelOffset));
		else
			host.DrawModel(instance);
		host.EndModelDraw();
		host.PopMatrix();
		NinjaMaterialState.LightingModeFlags &= ~1u;
		host.EndDraw();
		host.PostDraw(instance, 0, 0);
	}

	/// <summary>
	/// The label refresh <c>0x00607070</c>: copies the rotation to +0x38C, converts the float flag numbers, label and
	/// object number to integers like the constructor (here a "display on" number that is not below 1000, a NaN
	/// included, is moved back by 1000) and prints the four values on trace lines <c>0x1A001D..0x1A0020</c>
	/// (<c>0x0061CDB0</c>; the two flag numbers as doubles, the object number and label as integers).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607070)]
	public static void RefreshLabels(byte[] instance, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, RotationCopyOffset, Read(instance, RotationYOffset));
		float on = ReadSingle(instance, DisplayOnSourceOffset);
		uint wrapped = 0;
		if (1000.0f > on)
		{
			WriteInt(instance, DisplayOnFlagOffset, FloatingPointMath.TruncateToInt32(on));
		}
		else
		{
			WriteInt(instance, DisplayOnFlagOffset, FloatingPointMath.TruncateToInt32((double)on + -1000.0));
			wrapped = 1;
		}
		ConvertTail(instance, wrapped);
		ulong onBits = unchecked((ulong)BitConverter.DoubleToInt64Bits(on));
		ulong offBits = unchecked((ulong)BitConverter.DoubleToInt64Bits(ReadSingle(instance, DisplayOffSourceOffset)));
		host.Trace(0x1A001D, DisplayOnFormat, [unchecked((uint)onBits), (uint)(onBits >> 32)]);
		host.Trace(0x1A001E, DisplayOffFormat, [unchecked((uint)offBits), (uint)(offBits >> 32)]);
		host.Trace(0x1A001F, ObjectNumberFormat, [Read(instance, ObjectNumberOffset)]);
		host.Trace(0x1A0020, MessageLabelFormat, [Read(instance, MessageLabelOffset)]);
	}

	/// <summary>
	/// The target lookup <c>0x00607200</c>: unless the mode is 3, when vtable slot <c>0x44</c> with 30 returns non-zero,
	/// stores the low word of <c>0x007714CC</c> (given the parameter record's first dword and 0) at +0x340 and sets the
	/// talk target (<c>0x007706B0</c>) to that player (<c>0x0068D5A8</c>), or to 0 when the word is <c>0xFFFF</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the parameter record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607200)]
	public static void LookForTarget(byte[] instance, INativeMemory memory, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(ModeOffset)) == 3 || host.IsWithin(instance, 0x1E) == 0)
			return;
		ushort target = unchecked((ushort)host.FindTalkTarget(instance, memory.ReadUInt32(Read(instance, ParameterRecordOffset)), 0));
		BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(TargetIdOffset), target);
		host.SetTarget(instance, target == 0xFFFF ? 0 : host.FindPlayer(target));
	}

	/// <summary>
	/// The talk start <c>0x006072E0</c> (thiscall, one word argument): only for an object with a positive message label.
	/// When the id differs from <see cref="Scene2TransitionOverlay.DisplayId"/> the partner (+0x94) and target (+0x340)
	/// words become <c>0xFFFF</c>. Otherwise, for an existing player (<c>0x0068D5A8</c>) and a mode other than 3: sets
	/// mode 3, clears the step, stores the id in both words, sets the target (<c>0x007706B0</c>), and when the target word
	/// still equals the display id, runs <c>0x006854A8</c>(-1) and <c>0x00694C24</c>(0..3) on the player, then
	/// <c>0x00717D68</c> and <c>0x00718078</c>(display id); finally calls vtable slot <c>0x168</c> with 1 and clears
	/// +0x2B0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The stack argument (only its low word is used).</param>
	/// <param name="host">The callees.</param>
	[Original(0x006072E0)]
	public static void StartTalk(byte[] instance, uint argument, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint id = argument & 0xFFFF;
		if (ReadInt(instance, MessageLabelOffset) <= 0)
			return;
		if (id != Scene2TransitionOverlay.DisplayId)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(PartnerIdOffset), 0xFFFF);
			BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(TargetIdOffset), 0xFFFF);
			return;
		}
		uint player = host.FindPlayer(id);
		if (player == 0 || BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(ModeOffset)) == 3)
			return;
		BinaryPrimitives.WriteInt16LittleEndian(instance.AsSpan(ModeOffset), 3);
		SetStep(instance, 0);
		BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(PartnerIdOffset), (ushort)id);
		BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(TargetIdOffset), (ushort)id);
		host.SetTarget(instance, player);
		if (BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(TargetIdOffset)) == Scene2TransitionOverlay.DisplayId)
		{
			host.FacePlayer(player, -1);
			for (int slot = 0; slot < 4; slot++)
				host.ResetPlayerSlot(player, slot);
			host.OpenTalk();
			host.SetTalkPlayer(Scene2TransitionOverlay.DisplayId);
		}
		host.ModeChanged(instance, 1);
		Write(instance, CounterOffset, 0);
	}

	/// <summary>Releases this unit's town motion (<c>0x006073D0</c>): releases (<c>0x005B9BAC</c>) and clears <see cref="TownMotion"/> when it is set.</summary>
	/// <param name="releaseData">The routine <c>0x005B9BAC</c>.</param>
	[Original(0x006073D0)]
	public static void ReleaseTownMotion(Action<uint> releaseData)
	{
		ArgumentNullException.ThrowIfNull(releaseData);
		if (TownMotion == 0)
			return;
		releaseData(TownMotion);
		TownMotion = 0;
	}

	/// <summary>
	/// The conversions shared by the constructor and <see cref="RefreshLabels"/> after the "display on" number: the
	/// "display off" number (moved back by 1000, setting the wrapped flag, when it is not below 1000), then the label and
	/// object number, all truncated toward zero.
	/// </summary>
	private static void ConvertTail(byte[] instance, uint wrapped)
	{
		float off = ReadSingle(instance, DisplayOffSourceOffset);
		if (1000.0f > off)
		{
			WriteInt(instance, DisplayOffFlagOffset, FloatingPointMath.TruncateToInt32(off));
			Write(instance, WrappedOffset, wrapped);
		}
		else
		{
			WriteInt(instance, DisplayOffFlagOffset, FloatingPointMath.TruncateToInt32((double)off + -1000.0));
			Write(instance, WrappedOffset, 1);
		}
		WriteInt(instance, MessageLabelOffset, FloatingPointMath.TruncateToInt32(ReadSingle(instance, MessageLabelSourceOffset)));
		WriteInt(instance, ObjectNumberOffset, FloatingPointMath.TruncateToInt32(ReadSingle(instance, ObjectNumberSourceOffset)));
	}

	private static void SetStep(byte[] instance, short step) => BinaryPrimitives.WriteInt16LittleEndian(instance.AsSpan(StepOffset), step);

	private static Vector3 ReadVector(byte[] instance, int offset) =>
		new(ReadSingle(instance, offset), ReadSingle(instance, offset + 4), ReadSingle(instance, offset + 8));

	private static float ReadSingle(byte[] instance, int offset) => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset)));

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.Int32BitsToSingle(unchecked((int)memory.ReadUInt32(address)));

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static int ReadInt(byte[] instance, int offset) => BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);

	private static void WriteInt(byte[] instance, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>
/// The talking NPC object with vtable <c>0x00B1E000</c>, derived directly from <see cref="TalkNpcObject"/>: its
/// destructors.
/// </summary>
public static partial class NpcB1E000
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B1E000;

	/// <summary>The <c>0x00607450</c> destructor: stores <see cref="Vtable"/> and runs <see cref="TalkNpcObject.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607450)]
	public static void Destroy(byte[] instance, ITalkNpcObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		TalkNpcObject.Destroy(instance, host);
	}

	/// <summary>The <c>0x0060742C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060742C)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITalkNpcObjectHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}

/// <summary>The callees of <see cref="TalkNpcObject"/> and <see cref="NpcB1E000"/>.</summary>
public interface ITalkNpcObjectHost
{
	/// <summary>0x007B9C8C: releases the object's colliders.</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(byte[] instance);

	/// <summary>0x0078638C: the base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees the object's memory.</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>Vtable slot 0x168: the mode-changed hook.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	void ModeChanged(byte[] instance, int argument);

	/// <summary>0x00772358 (thiscall, one argument): the locomotion step.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The dword at +8 of the parameter record.</param>
	void Locomote(byte[] instance, uint argument);

	/// <summary>Vtable slot 0x48 (thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The raw float at +4 of the parameter record.</param>
	/// <param name="second">The rotation at +0x60.</param>
	void Slot48(byte[] instance, uint first, uint second);

	/// <summary>Vtable slot 0x4C (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void Slot4C(byte[] instance);

	/// <summary>0x007AAA30 (thiscall, one float): whether the motion is at a frame.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="frame">The frame.</param>
	/// <returns>Non-zero when it is.</returns>
	int IsMotionFrame(byte[] instance, float frame);

	/// <summary>Vtable slot 0x170 (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void Slot170(byte[] instance);

	/// <summary>0x007751B0 (thiscall): the facing value, returned in <c>st0</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The facing value.</returns>
	float GetFacing(byte[] instance);

	/// <summary>0x0082D990: pushes the matrix stack (source in <c>ecx</c>).</summary>
	/// <param name="source">The matrix to push (<c>0</c>: the current one).</param>
	void PushMatrix(uint source);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms a vector by a matrix (matrix in <c>ecx</c>, input in <c>edx</c>, output on the stack).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="x">The input X.</param>
	/// <param name="y">The input Y.</param>
	/// <param name="z">The input Z.</param>
	/// <returns>The transformed vector.</returns>
	(float X, float Y, float Z) TransformVector(uint matrix, float x, float y, float z);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00771C8C (thiscall, four arguments): walks to a point.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="x">The X coordinate.</param>
	/// <param name="y">The Y coordinate.</param>
	/// <param name="z">The Z coordinate.</param>
	/// <param name="flag">The flag (always 0 here).</param>
	void WalkTo(byte[] instance, float x, float y, float z, int flag);

	/// <summary>0x007B6880 (thiscall): the step tail.</summary>
	/// <param name="instance">The object.</param>
	void FinishStep(byte[] instance);

	/// <summary>0x0068D5A8 (cdecl): the player with an id.</summary>
	/// <param name="id">The id.</param>
	/// <returns>The player, or 0.</returns>
	uint FindPlayer(uint id);

	/// <summary>0x0061CDB0 (cdecl): prints a trace line.</summary>
	/// <param name="line">The trace line id.</param>
	/// <param name="format">The format string address.</param>
	/// <param name="arguments">The remaining dword arguments.</param>
	void Trace(uint line, uint format, ReadOnlySpan<uint> arguments);

	/// <summary>0x00771160 (thiscall, one argument): applies a body shape record.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record address.</param>
	void ApplyBodyShape(byte[] instance, uint record);

	/// <summary>0x007B9A88 (thiscall, two arguments): initializes the collider set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The collider table address.</param>
	/// <param name="count">The template count.</param>
	void InitializeColliders(byte[] instance, uint table, uint count);

	/// <summary>0x007B4F54 (thiscall): registers the field entity.</summary>
	/// <param name="instance">The object.</param>
	void RegisterFieldEntity(byte[] instance);

	/// <summary>0x0078730C (thiscall): updates the body center at +0x300.</summary>
	/// <param name="instance">The object.</param>
	void UpdateBodyCenter(byte[] instance);

	/// <summary>Vtable slot 0x164 (thiscall, two arguments): the level update.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="low">The lower bound.</param>
	/// <param name="high">The upper bound.</param>
	void UpdateLevel(byte[] instance, int low, int high);

	/// <summary>0x007865E8 (thiscall, one argument): the base constructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>0x00807AC0: the current area id.</summary>
	/// <returns>The area id.</returns>
	int GetAreaId();

	/// <summary>0x008172D4 (TObject::set_parent, thiscall on the node): moves a task under a parent.</summary>
	/// <param name="node">The task's native address.</param>
	/// <param name="parent">The new parent.</param>
	void SetParent(uint node, uint parent);

	/// <summary>One of the mode vtable slots <c>0x154</c>, <c>0x158</c>, <c>0x15C</c> or <c>0x160</c> (thiscall).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The slot's byte offset in the vtable.</param>
	void RunModeSlot(byte[] instance, int slot);

	/// <summary>0x007AA094 (thiscall): advances the motion.</summary>
	/// <param name="instance">The object.</param>
	void UpdateMotion(byte[] instance);

	/// <summary>0x006DC358: whether the message label must not be shown now.</summary>
	/// <returns>Non-zero to suppress the label.</returns>
	uint IsLabelSuppressed();

	/// <summary>0x006946A8 (cdecl): shows the object's label.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The second argument (always -1 here).</param>
	void ShowLabel(byte[] instance, int argument);

	/// <summary>0x00807D60: whether the position is synchronized.</summary>
	/// <returns>Non-zero when it is.</returns>
	uint IsSyncActive();

	/// <summary>0x008056B0 (cdecl, five arguments): sends the position and rotation.</summary>
	/// <param name="instance">The object holding the position.</param>
	/// <param name="positionOffset">The position's offset in <paramref name="instance"/>.</param>
	/// <param name="target">The second argument (always -1 here).</param>
	/// <param name="angle">The rotation word.</param>
	/// <param name="kind">The fourth argument (always 2 here).</param>
	/// <param name="flags">The fifth argument (always 0 here).</param>
	void SendPosition(byte[] instance, int positionOffset, int target, uint angle, int kind, int flags);

	/// <summary>0x006BC260 (cdecl): whether a quest flag is set in a holder.</summary>
	/// <param name="holder">The holder.</param>
	/// <param name="flag">The flag number.</param>
	/// <returns>Non-zero when it is set.</returns>
	uint CheckQuestFlag(uint holder, int flag);

	/// <summary>0x007B52C4 (thiscall, two arguments): shows the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (always 0 here).</param>
	/// <param name="second">The second argument (always 1 here).</param>
	void Show(byte[] instance, int first, int second);

	/// <summary>0x007B52EC (thiscall, two arguments): hides the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (always 0 here).</param>
	/// <param name="second">The second argument (always 1 here).</param>
	void Hide(byte[] instance, int first, int second);

	/// <summary>Vtable slot 0x24 (thiscall, two arguments): whether the object may be drawn.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at +0x3A0.</param>
	/// <param name="second">The dword at +0x3A4.</param>
	/// <returns>Non-zero when it may.</returns>
	uint CheckDraw(byte[] instance, uint first, uint second);

	/// <summary>0x00794548 (cdecl): the draw prologue.</summary>
	/// <param name="instance">The object.</param>
	void BeginDraw(byte[] instance);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x008316B4: translates a matrix by a vector (matrix in <c>ecx</c>, vector address in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="instance">The object holding the vector.</param>
	/// <param name="vectorOffset">The vector's offset in <paramref name="instance"/>.</param>
	void TranslateMatrix(uint matrix, byte[] instance, int vectorOffset);

	/// <summary>0x0082FA9C: begins a model draw.</summary>
	void BeginModelDraw();

	/// <summary>0x0082E1E8 (cdecl): draws a plain model.</summary>
	/// <param name="model">The model.</param>
	void DrawPlainModel(uint model);

	/// <summary>0x007AA668 (thiscall): draws the object's model.</summary>
	/// <param name="instance">The object.</param>
	void DrawModel(byte[] instance);

	/// <summary>0x0082FAAC: ends a model draw.</summary>
	void EndModelDraw();

	/// <summary>0x00794750: the draw epilogue.</summary>
	void EndDraw();

	/// <summary>0x00779D4C (thiscall, two arguments): the post-draw step.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (always 0 here).</param>
	/// <param name="second">The second argument (always 0 here).</param>
	void PostDraw(byte[] instance, uint first, uint second);

	/// <summary>Vtable slot 0x44 (thiscall, one argument): whether a player is within a range.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="range">The range (always 30 here).</param>
	/// <returns>Non-zero when one is.</returns>
	uint IsWithin(byte[] instance, int range);

	/// <summary>0x007714CC (thiscall, two arguments): finds the talk target; only the low word of the result is used.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The parameter record's first dword.</param>
	/// <param name="second">The second argument (always 0 here).</param>
	/// <returns>The result (its low word is the target id).</returns>
	uint FindTalkTarget(byte[] instance, uint first, uint second);

	/// <summary>0x007706B0 (thiscall, one argument): sets the talk target.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="player">The player, or 0.</param>
	void SetTarget(byte[] instance, uint player);

	/// <summary>0x006854A8 (thiscall on the player, one argument).</summary>
	/// <param name="player">The player.</param>
	/// <param name="argument">The argument (always -1 here).</param>
	void FacePlayer(uint player, int argument);

	/// <summary>0x00694C24 (thiscall on the player, one argument).</summary>
	/// <param name="player">The player.</param>
	/// <param name="slot">The slot index (0 to 3).</param>
	void ResetPlayerSlot(uint player, int slot);

	/// <summary>0x00717D68: opens the talk window.</summary>
	void OpenTalk();

	/// <summary>0x00718078 (cdecl): sets the talking player id.</summary>
	/// <param name="id">The id.</param>
	void SetTalkPlayer(uint id);
}
