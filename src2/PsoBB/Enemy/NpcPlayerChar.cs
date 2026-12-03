using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Rendering;

namespace PsoBB.Enemy;

/// <summary>
/// The player-character NPC object (vtable <c>0x00B1DA00</c>, settings <c>npcplayerchar.dat</c>, motions
/// <c>npcapcmot.bml</c>): its destructors, shared resources, motion loading, the per-node draw callback that lifts the
/// head and tints nodes, the barycentric blend weights and the model-node walk its draw pass uses.
/// </summary>
public static partial class NpcPlayerChar
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B1DA00;

	/// <summary>The number of object slots in <see cref="Slots"/>.</summary>
	public const int SlotCapacity = 64;

	/// <summary>The sound the <c>0x00605C88</c> step plays at the object's position.</summary>
	public const int AmbientSound = 9;

	/// <summary>The offset of the position the sound is played at.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the selector the node offset step looks the record up with.</summary>
	public const int RecordIndexOffset = 0x3C0;

	/// <summary>The offset of the word that, when zero, lifts the head node.</summary>
	public const int HeadLiftOffset = 0x3C4;

	/// <summary>The offset of the character record pointer.</summary>
	public const int CharacterOffset = 0x3CC;

	/// <summary>The offset of the motion buffer allocated by <see cref="LoadMotion"/>.</summary>
	public const int MotionBufferOffset = 0x3E8;

	/// <summary>The offset of the motion load result.</summary>
	public const int MotionResultOffset = 0x3EC;

	/// <summary>The offset of the motion load output block.</summary>
	public const int MotionOutputOffset = 0x3F0;

	/// <summary>The offset of the triangle cell <see cref="ComputeBlendWeights"/> stores.</summary>
	public const int BlendCellOffset = 0x3F8;

	/// <summary>The offset of the first blend weight (one minus the other two).</summary>
	public const int BlendWeight0Offset = 0x3FC;

	/// <summary>The offset of the second blend weight.</summary>
	public const int BlendWeight1Offset = 0x400;

	/// <summary>The offset of the third blend weight.</summary>
	public const int BlendWeight2Offset = 0x404;

	/// <summary>The offset of the signed 16-bit color animation index (-1 for none).</summary>
	public const int ColorAnimationOffset = 0x45C;

	/// <summary>The offset of the color animation blend factor (float).</summary>
	public const int ColorBlendOffset = 0x494;

	/// <summary>The offset of the NPC record pointer <see cref="Setup"/> stores.</summary>
	public const int NpcRecordOffset = 0x450;

	/// <summary>The offset of the first motion list.</summary>
	public const int FirstMotionListOffset = 0x418;

	/// <summary>The offset of the second motion list.</summary>
	public const int SecondMotionListOffset = 0x41C;

	/// <summary>The offset of the third motion list.</summary>
	public const int ThirdMotionListOffset = 0x420;

	/// <summary>The offset of the selected motion entry.</summary>
	public const int SelectedMotionOffset = 0x3DC;

	/// <summary>The per-model motion rows (44 bytes each).</summary>
	public const uint MotionRows = 0x009B5B68;

	/// <summary>The size of a row of <see cref="MotionRows"/>.</summary>
	public const uint MotionRowSize = 44;

	/// <summary>The dword at <c>0x0092E2CC</c> an empty motion entry's second word is set to.</summary>
	public const uint EmptyEntryValue = 0;

	/// <summary>The color callback <see cref="Setup"/> stores at +0x448.</summary>
	public const uint ColorCallback = 0x005E4678;

	/// <summary>The offset of the target vertex stream pointer <see cref="BlendVertices"/> writes (the three source
	/// stream pointers follow it).</summary>
	public const int TargetStreamOffset = 0x408;

	/// <summary>The most blocks <see cref="BlendVertices"/> walks.</summary>
	public const int BlendBlockLimit = 1000;

	/// <summary>The offset of the motion entry table <see cref="Draw"/> searches.</summary>
	public const int MotionTableOffset = 0x3E0;

	/// <summary>The offset of the motion entry <see cref="Draw"/> found last.</summary>
	public const int MotionEntryOffset = 0x3E4;

	/// <summary>The size in bytes of the motion entry table.</summary>
	public const uint MotionTableSize = 0x23600;

	/// <summary>The size in bytes of one motion entry.</summary>
	public const uint MotionEntrySize = 0x46C;

	/// <summary>The native address of the lighting mode flags (<c>0x00AF034C</c>) that <see cref="Draw"/> sets bit 0 of.</summary>
	public const uint LightingModeFlagsAddress = 0x00AF034C;

	/// <summary>The offset of the node callback <see cref="DrawLayer"/> installs.</summary>
	public const int NodeCallbackOffset = 0x4F0;

	/// <summary>The node callback <see cref="DrawLayer"/> installs (<see cref="DrawNodeCallback"/>).</summary>
	public const uint NodeCallbackFunction = 0x006050B8;

	/// <summary>The model drawer <see cref="DrawLayer"/> walks the nodes with.</summary>
	public const uint ModelDrawer = 0x008321D8;

	/// <summary>The size of the motion buffer <see cref="LoadMotion"/> allocates.</summary>
	public const uint MotionBufferSize = 0x44000;

	/// <summary>The size of the settings buffer <see cref="LoadShared"/> allocates.</summary>
	public const uint SettingsBufferSize = 0x1C00;

	/// <summary>The size of the motion loader <see cref="LoadShared"/> allocates.</summary>
	public const uint MotionLoaderSize = 0x440;

	/// <summary>The motion descriptor (<c>npcapcmot.bml</c>) the motion loader is constructed with.</summary>
	public const uint MotionDescriptor = 0x009C3E40;

	/// <summary>The table of motion file names indexed by the character model index.</summary>
	public const uint MotionNameTable = 0x009B5980;

	/// <summary>The four per-difficulty tables of record pointers.</summary>
	public const uint DifficultyRecordTables = 0x009C3E58;

	/// <summary>The table of per-kind handler addresses (<see cref="KindCount"/> entries).</summary>
	public const uint KindHandlers = 0x009C39C0;

	/// <summary>The number of kinds in <see cref="KindHandlers"/>.</summary>
	public const uint KindCount = 0xED;

	/// <summary>The handler that marks a record as a player-character NPC.</summary>
	public const uint PlayerCharHandler = 0x005EAFC8;

	/// <summary>The head lift at <c>0x0092E2F4</c>.</summary>
	public const float HeadLift = 4.0f;

	/// <summary>The value at <c>0x0092E2F8</c> used when the head is not lifted.</summary>
	public const float NoHeadLift = 0.0f;

	/// <summary>The one at <c>0x0092E314</c> the blend weights are completed to.</summary>
	public const float WeightTotal = 1.0f;

	/// <summary>The number of corners per blend cell.</summary>
	private const int CellCornerCount = 3;

	private static readonly (uint Live, uint Saved)[] SavedRenderGlobals =
	[
		(0x00AF034C, 0x00AAB518), (0x00AF0360, 0x00AAB504), (0x00AF0364, 0x00AAB500), (0x00AF0370, 0x00AAB508),
		(0x00AF0374, 0x00AAB50C), (0x00AF0378, 0x00AAB510), (0x00AF037C, 0x00AAB514),
	];

	/// <summary>Gets the object slots at <c>0x00A8E340</c> the effect pass walks (0 for an empty slot).</summary>
	public static uint[] Slots => PsoBB.Game.CharacterModelObject.OwnerTable;

	/// <summary>Gets or sets the object the node callback works on at <c>0x00A8E448</c>.</summary>
	[OriginalGlobal(0x00A8E448)]
	public static uint ActiveObject { get; set; }

	/// <summary>Gets or sets the node that always takes the color animation at <c>0x00A8E44C</c>.</summary>
	[OriginalGlobal(0x00A8E44C)]
	public static short ColorNode { get; set; }

	/// <summary>Gets the three nodes at <c>0x00A8E450</c> that take the color animation while bit 2 of <see cref="DrawFlags"/> is set.</summary>
	[OriginalGlobal(0x00A8E450)]
	public static short[] HighlightNodes { get; } = new short[3];

	/// <summary>Gets or sets the index of the node being drawn at <c>0x00A8E464</c>.</summary>
	[OriginalGlobal(0x00A8E464)]
	public static int NodeCounter { get; set; }

	/// <summary>Gets or sets the draw flags at <c>0x00A8E46C</c>: bit 0 once a material color was applied, bit 2 to tint the highlight nodes.</summary>
	[OriginalGlobal(0x00A8E46C)]
	public static uint DrawFlags { get; set; }

	/// <summary>Gets or sets the settings buffer holding <c>npcplayerchar.dat</c> at <c>0x00A8E470</c> (0 when not loaded).</summary>
	public static uint SettingsBuffer
	{
		get => PsoBB.Game.CharacterModelObject.SharedBuffer;
		set => PsoBB.Game.CharacterModelObject.SharedBuffer = value;
	}

	/// <summary>Gets or sets the shared motion loader at <c>0x00A8E474</c> (0 when not loaded).</summary>
	public static uint MotionLoader
	{
		get => PsoBB.Game.CharacterModelObject.SharedObject;
		set => PsoBB.Game.CharacterModelObject.SharedObject = value;
	}

	/// <summary>Gets or sets the slot count at <c>0x00A8E478</c>.</summary>
	[OriginalGlobal(0x00A8E478)]
	public static uint SlotCount { get; set; }

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E4A0</c> (0 when not loaded).</summary>
	public static uint Textures
	{
		get => NpcE00.Textures;
		set => NpcE00.Textures = value;
	}

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E4A4</c> (0 when not loaded).</summary>
	public static uint Data
	{
		get => NpcE00.Data;
		set => NpcE00.Data = value;
	}

	/// <summary>Gets or sets the type-table word at <c>0x009C3E50</c> <see cref="Setup"/> stores at +4.</summary>
	public static uint TypeName
	{
		get => PsoBB.Game.CharacterModelObject.TypeName;
		set => PsoBB.Game.CharacterModelObject.TypeName = value;
	}

	/// <summary>Gets or sets the settings file name pointer at <c>0x009C3E54</c> (<c>npcplayerchar.dat</c>).</summary>
	[OriginalGlobal(0x009C3E54)]
	public static uint SettingsFileName { get; set; } = 0x0092ED58;

	/// <summary>Gets or sets the matrix save cursor at <c>0x00AAB530</c>: when set, the node walk saves each node's matrix there and advances it by 0x40.</summary>
	[OriginalGlobal(0x00AAB530)]
	public static uint MatrixSaveCursor { get; set; }

	/// <summary>Gets the triangle corners of each blend cell at <c>0x009C3DE0</c> (three corner indices per cell).</summary>
	[OriginalGlobal(0x009C3DE0)]
	public static int[] CellCorners { get; } = [1, 3, 0, 0, 4, 3, 3, 5, 4, 1, 3, 2, 2, 6, 3, 3, 5, 6, 2, 6, 7, 8, 7, 2];

	/// <summary>Gets the corner coordinates at <c>0x009C3D80</c> as (x, y) pairs.</summary>
	[OriginalGlobal(0x009C3D80)]
	public static float[] Corners { get; } = [0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.5f, 0f, 1f, 0f, 1f, 0f, 1f, 1f, 1f, 1f, 0f];

	/// <summary>The <c>0x00605C38</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605C38)]
	public static void Destroy(byte[] instance, INpcPlayerCharHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x00605C14</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605C14)]
	public static void DeletingDestroy(byte[] instance, uint flags, INpcPlayerCharHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary><c>0x00605C88</c>: plays sound <see cref="AmbientSound"/> at the object's position (+0x38) through <c>0x00814298</c>.</summary>
	/// <param name="instance">The native address of the object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The sound call's result (the original's <c>eax</c>).</returns>
	[Original(0x00605C88)]
	public static uint PlayAmbientSound(uint instance, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.PlaySound(AmbientSound, unchecked(instance + PositionOffset), 0, 0);
	}

	/// <summary>
	/// <c>0x00605C9C</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x00605C9C)]
	public static void Release(INpcPlayerCharHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}

	/// <summary>
	/// <c>0x00605B18</c>: allocates the settings buffer and loads <see cref="SettingsFileName"/> into it (0x5B9910) unless
	/// it is loaded, allocates and constructs the motion loader for <see cref="MotionDescriptor"/> (0x5B7A84) unless it
	/// exists (storing 0 when the allocation fails), then empties every slot and the slot count.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>Always 0 (the original's <c>eax</c>).</returns>
	[Original(0x00605B18)]
	public static uint LoadShared(INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (SettingsBuffer == 0)
		{
			SettingsBuffer = host.Allocate(SettingsBufferSize);
			host.LoadFile(SettingsFileName, SettingsBuffer);
		}

		if (MotionLoader == 0)
		{
			uint loader = host.Allocate(MotionLoaderSize);
			if (loader != 0)
				host.ConstructMotionLoader(loader, 1, MotionDescriptor, 0, 0, 0);
			MotionLoader = loader;
		}

		Array.Clear(Slots);
		SlotCount = 0;
		return 0;
	}

	/// <summary>
	/// <c>0x00605950</c>: allocates the motion buffer (0x82E940) into +0x3E8, looks up the character's model index
	/// (0x4E6F24 on +0x3CC) and loads that entry of <see cref="MotionNameTable"/> into the buffer (0x5BA3F4) with the
	/// output block at +0x3F0, storing the result at +0x3EC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="address">The native address of the object.</param>
	/// <param name="memory">Memory that holds <see cref="MotionNameTable"/>.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The load result (the original's <c>eax</c>).</returns>
	[Original(0x00605950)]
	public static uint LoadMotion(byte[] instance, uint address, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, MotionBufferOffset, host.AllocateMotionBuffer(MotionBufferSize));
		int index = host.GetModelIndex(Read(instance, CharacterOffset));
		uint name = memory.ReadUInt32(unchecked(MotionNameTable + (uint)index * 4));
		uint result = host.LoadMotionFile(name, Read(instance, MotionBufferOffset), unchecked(address + MotionOutputOffset), 0);
		Write(instance, MotionResultOffset, result);
		return result;
	}

	/// <summary>
	/// <c>0x00605140</c>: looks up the object's record (entry +0x3C0 of the table for
	/// <see cref="MagicDamageCalculator.DifficultyLevel"/>) and, when the record is not <c>-8</c>, its kind byte (+9) is
	/// below <see cref="KindCount"/>, that kind's handler is <see cref="PlayerCharHandler"/> and the node being drawn is
	/// node 1, translates the current matrix by (0, <see cref="HeadLift"/>, 0) when +0x3C4 is zero or (0, 0, 0) otherwise.
	/// </summary>
	/// <param name="instance">The native address of the object.</param>
	/// <param name="memory">Memory that holds the object and the tables.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605140)]
	public static void ApplyNodeOffset(uint instance, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint table = memory.ReadUInt32(unchecked(DifficultyRecordTables + (uint)MagicDamageCalculator.DifficultyLevel * 4));
		uint record = memory.ReadUInt32(unchecked(table + memory.ReadUInt32(unchecked(instance + RecordIndexOffset)) * 4));
		if (unchecked(record + 8) == 0)
			return;
		uint kind = memory.ReadByte(unchecked(record + 9));
		if (kind >= KindCount || memory.ReadUInt32(KindHandlers + kind * 4) != PlayerCharHandler)
			return;
		if (NodeCounter != 1)
			return;
		float lift = memory.ReadUInt32(unchecked(instance + HeadLiftOffset)) == 0 ? HeadLift : NoHeadLift;
		host.Translate(0f, lift, 0f);
	}

	/// <summary>
	/// <c>0x006051B4</c>: writes the object's node color to <paramref name="output"/>: (1, 0, 0, 0) when the animation
	/// index at +0x45C is -1; otherwise the animation record (0x5E4AC8) gives two colors, and a record of type 1 blends
	/// them by the float at +0x494 (<c>(b - a) * t + a</c> in double precision) while any other type takes the first.
	/// </summary>
	/// <param name="instance">The native address of the object.</param>
	/// <param name="output">The 16-byte color (four floats).</param>
	/// <param name="memory">Memory that holds the object and the animation record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006051B4)]
	public static void ReadNodeColor(uint instance, Span<byte> output, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int index = (short)memory.ReadUInt16(unchecked(instance + ColorAnimationOffset));
		if (index == -1)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(output, 0x3F800000);
			BinaryPrimitives.WriteUInt32LittleEndian(output[4..], 0);
			BinaryPrimitives.WriteUInt32LittleEndian(output[8..], 0);
			BinaryPrimitives.WriteUInt32LittleEndian(output[12..], 0);
			return;
		}

		uint record = host.GetColorAnimation(index);
		if (memory.ReadUInt32(record) == 1)
		{
			double t = ReadSingle(memory, unchecked(instance + ColorBlendOffset));
			for (uint k = 0; k < 4; k++)
			{
				double a = ReadSingle(memory, unchecked(record + 4 + 4 * k));
				double b = ReadSingle(memory, unchecked(record + 0x14 + 4 * k));
				BinaryPrimitives.WriteInt32LittleEndian(output[(int)(4 * k)..], BitConverter.SingleToInt32Bits((float)((b - a) * t + a)));
			}

			return;
		}

		for (uint k = 0; k < 4; k++)
			BinaryPrimitives.WriteUInt32LittleEndian(output[(int)(4 * k)..], memory.ReadUInt32(unchecked(record + 4 + 4 * k)));
	}

	/// <summary>
	/// <c>0x00605270</c>: unless <paramref name="color"/> is empty (the original's null pointer) or bit 0 of
	/// <see cref="DrawFlags"/> is set, switches <see cref="NinjaMaterialState.LightingModeFlags"/> to ambient packing
	/// (clears 0x20, sets 0x10), applies the material color (0x82D710) and sets bit 0 of <see cref="DrawFlags"/>.
	/// </summary>
	/// <param name="color">The 16-byte color, or empty for none.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605270)]
	public static void ApplyNodeColor(ReadOnlySpan<byte> color, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (color.IsEmpty || (DrawFlags & 1) != 0)
			return;
		NinjaMaterialState.LightingModeFlags = (NinjaMaterialState.LightingModeFlags & ~0x20u) | 0x10u;
		host.SetMaterialColor(color);
		DrawFlags |= 1;
	}

	/// <summary>
	/// <c>0x006050B8</c>: the per-node draw callback. Runs <see cref="ApplyNodeOffset"/> on <see cref="ActiveObject"/>;
	/// tints the node with <see cref="ReadNodeColor"/> and <see cref="ApplyNodeColor"/> when it is <see cref="ColorNode"/>,
	/// and again when it is one of <see cref="HighlightNodes"/> while bit 2 of <see cref="DrawFlags"/> is set; then
	/// advances <see cref="NodeCounter"/>.
	/// </summary>
	/// <param name="memory">Memory that holds the object, its tables and records.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006050B8)]
	public static void DrawNodeCallback(INativeMemory memory, INpcPlayerCharHost host)
	{
		int node = NodeCounter;
		ApplyNodeOffset(ActiveObject, memory, host);
		Span<byte> color = stackalloc byte[16];
		if (node == ColorNode)
		{
			ReadNodeColor(ActiveObject, color, memory, host);
			ApplyNodeColor(color, host);
		}

		if ((node == HighlightNodes[0] || node == HighlightNodes[1] || node == HighlightNodes[2]) && (DrawFlags & 4) != 0)
		{
			ReadNodeColor(ActiveObject, color, memory, host);
			ApplyNodeColor(color, host);
		}

		NodeCounter = unchecked(NodeCounter + 1);
	}

	/// <summary>
	/// <c>0x00604550</c>: classifies the point (<see cref="TriangleGridClassifier.Classify"/>) and stores its cell at
	/// +0x3F8 and its barycentric weights in the cell's triangle (corners <see cref="CellCorners"/> of
	/// <see cref="Corners"/>): <c>u = (x - x0) / (x2 - x0)</c> at +0x404, <c>v = ((y - y0) - (y2 - y0) * u) / (y1 - y0)</c>
	/// at +0x400 and <c>1 - (u + v)</c> at +0x3FC, all in double precision.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="x">The first float of the point record.</param>
	/// <param name="y">The second float of the point record.</param>
	/// <returns>The cell (the original's <c>eax</c>).</returns>
	[Original(0x00604550)]
	public static int ComputeBlendWeights(Span<byte> instance, float x, float y)
	{
		int cell = TriangleGridClassifier.Classify(x, y);
		BinaryPrimitives.WriteInt32LittleEndian(instance[BlendCellOffset..], cell);
		int first = CellCorners[cell * CellCornerCount], second = CellCorners[cell * CellCornerCount + 1], third = CellCorners[cell * CellCornerCount + 2];
		double x0 = Corners[2 * first], y0 = Corners[2 * first + 1];
		double y1 = Corners[2 * second + 1];
		double x2 = Corners[2 * third], y2 = Corners[2 * third + 1];
		double u = ((double)x - x0) / (x2 - x0);
		double v = (((double)y - y0) - (y2 - y0) * u) / (y1 - y0);
		WriteSingle(instance, BlendWeight2Offset, u);
		WriteSingle(instance, BlendWeight1Offset, v);
		WriteSingle(instance, BlendWeight0Offset, WeightTotal - (u + v));
		return cell;
	}

	/// <summary>
	/// <c>0x00604DE8</c>: walks a model-node list (flags +0, model +4, position +8, angles +0x14, scale +0x20, child
	/// +0x2C, sibling +0x30). For each node it pushes a matrix; when the low three flags are all set it saves the matrix
	/// (<see cref="MatrixSaveCursor"/>) and then runs the node callback, otherwise it translates (flag 1 clear), rotates
	/// (flag 2 clear, alternate order from flag 0x20) and scales (flag 4 clear), runs the node callback and then saves
	/// the matrix; then the model callback on +4 unless flag 8, the children unless flag 0x10, and pops the matrix.
	/// </summary>
	/// <param name="node">The native address of the first node (must not be 0).</param>
	/// <param name="nodeCallback">The callback given each node (0 for none).</param>
	/// <param name="modelCallback">The callback given each node's model (0 for none).</param>
	/// <param name="memory">Memory that holds the nodes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00604DE8)]
	public static void WalkNodes(uint node, uint nodeCallback, uint modelCallback, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		do
		{
			uint flags = memory.ReadUInt32(node);
			host.PushMatrix();
			if ((flags & 7) == 7)
			{
				SaveMatrix(host);
				if (nodeCallback != 0)
					host.CallNodeCallback(nodeCallback, node);
			}
			else
			{
				if ((flags & 1) == 0)
					host.TranslateBy(unchecked(node + 8));
				if ((flags & 2) == 0)
					host.RotateBy(unchecked(node + 0x14), flags & 0x20);
				if ((flags & 4) == 0)
					host.ScaleBy(unchecked(node + 0x20));
				if (nodeCallback != 0)
					host.CallNodeCallback(nodeCallback, node);
				SaveMatrix(host);
			}

			if ((flags & 8) == 0 && modelCallback != 0)
				host.CallNodeCallback(modelCallback, memory.ReadUInt32(unchecked(node + 4)));
			if ((flags & 0x10) == 0)
				WalkNodes(memory.ReadUInt32(unchecked(node + 0x2C)), nodeCallback, modelCallback, memory, host);
			host.PopMatrix();
			node = memory.ReadUInt32(unchecked(node + 0x30));
		}
		while (node != 0);
	}

	/// <summary>
	/// <c>0x00605998</c>: the effect pass. For each non-empty slot whose visibility check (vtable slot 0x24 with +0x3A0
	/// and +0x3A4) passes, whose +0x398 is 1, +0x3C8 is 3 and effect id +0x43C is not -1, whose effect state
	/// (0x5D783C) is 1 and whose effect (0x5D7AF0) exists: begins pass 2 (0x7A94A0), saves the render globals, applies
	/// the kind motion (0x604EF8), draws layer 0x30 and, when +0x484 has bit 0x400, layer 0x23 (variant 1 for kind 0x89),
	/// restores the render globals, resets the render state (0x7A9044) and ends the pass (0x7A94B0).
	/// </summary>
	/// <param name="memory">Memory that holds the objects and the render globals.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605998)]
	public static void DrawEffectLayers(INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (int k = 0; k < SlotCapacity; k++)
		{
			uint candidate = Slots[k];
			if (candidate == 0)
				continue;
			if (host.CheckVisible(candidate, memory.ReadUInt32(unchecked(candidate + 0x3A0)), memory.ReadUInt32(unchecked(candidate + 0x3A4))) == 0)
				continue;
			uint instance = Slots[k];
			if (memory.ReadUInt32(unchecked(instance + 0x398)) != 1 || memory.ReadUInt32(unchecked(instance + 0x3C8)) != 3)
				continue;
			uint effectId = memory.ReadUInt32(unchecked(instance + 0x43C));
			if (effectId == 0xFFFFFFFF || host.GetEffectState(effectId) != 1)
				continue;
			uint effect = host.GetEffect(memory.ReadUInt32(unchecked(instance + 0x43C)));
			if (effect == 0)
				continue;
			DrawEffect(instance, effect, 2, memory, host);
		}
	}

	private static void DrawEffect(uint instance, uint effect, int mode, INativeMemory memory, INpcPlayerCharHost host)
	{
		host.BeginEffectPass(mode);
		foreach ((uint live, uint saved) in SavedRenderGlobals)
			memory.WriteUInt32(saved, memory.ReadUInt32(live));
		host.ApplyKindMotion(instance, effect);
		host.DrawLayer(instance, effect, 0, 0x30);
		if ((memory.ReadUInt32(unchecked(instance + 0x484)) & 0x400) != 0)
			host.DrawLayer(instance, effect, memory.ReadByte(unchecked(instance + 0x440)) == 0x89 ? 1 : 0, 0x23);
		foreach ((uint live, uint saved) in SavedRenderGlobals)
			memory.WriteUInt32(live, memory.ReadUInt32(saved));
		host.ResetRenderState();
		host.FinishEffectPass();
	}

	/// <summary>
	/// <c>0x006041DC</c>: blends the vertex stream at +0x408 from the three source streams at +0x40C, +0x410 and +0x414
	/// (each reached through three pointers: <c>[[[p]] + 4]</c>) with the weights +0x3FC..+0x404. The target stream is a
	/// run of blocks with an 8-byte header (type byte +0, vertex count word +6; the source streams are advanced the same
	/// way). Type 0x29 vertices hold a position and a normal, type 0x2C vertices one more word whose high half is the
	/// truncated weighted sum of the sources' high halves; any other type ends the walk, as do 1000 blocks. Positions are
	/// the weighted sums of the sources, normals too, normalized unless their length is zero.
	/// </summary>
	/// <param name="instance">The native address of the object.</param>
	/// <param name="memory">Memory that holds the object, the pointer chains and the streams.</param>
	/// <returns>Always 1.</returns>
	[Original(0x006041DC)]
	public static int BlendVertices(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint target = StreamStart(memory, unchecked(instance + TargetStreamOffset));
		uint first = StreamStart(memory, unchecked(instance + TargetStreamOffset + 4));
		uint second = StreamStart(memory, unchecked(instance + TargetStreamOffset + 8));
		uint third = StreamStart(memory, unchecked(instance + TargetStreamOffset + 12));
		double weight0 = ReadSingle(memory, unchecked(instance + BlendWeight0Offset));
		double weight1 = ReadSingle(memory, unchecked(instance + BlendWeight1Offset));
		double weight2 = ReadSingle(memory, unchecked(instance + BlendWeight2Offset));
		int remaining = BlendBlockLimit;
		while (true)
		{
			int type = memory.ReadByte(target) switch
			{
				0x29 => 3,
				0x2C => 4,
				0xFF => -1,
				_ => -2,
			};
			remaining--;
			if (type < 0)
				return 1;
			int count = memory.ReadUInt16(unchecked(target + 6));
			target = unchecked(target + 8);
			first = unchecked(first + 8);
			second = unchecked(second + 8);
			third = unchecked(third + 8);
			for (; count > 0; count--)
			{
				for (int k = 0; k < 3; k++)
				{
					WriteMemorySingle(memory, target, (float)BlendSingles(memory, first, second, third, weight0, weight1, weight2));
					target = unchecked(target + 4);
					first = unchecked(first + 4);
					second = unchecked(second + 4);
					third = unchecked(third + 4);
				}

				int extra = type;
				if (type >= 3)
				{
					Vector3 normal = new(
						(float)BlendSingles(memory, first, second, third, weight0, weight1, weight2),
						(float)BlendSingles(memory, unchecked(first + 4), unchecked(second + 4), unchecked(third + 4), weight0, weight1, weight2),
						(float)BlendSingles(memory, unchecked(first + 8), unchecked(second + 8), unchecked(third + 8), weight0, weight1, weight2));
					first = unchecked(first + 12);
					second = unchecked(second + 12);
					third = unchecked(third + 12);
					float length = normal.Length();
					if (length != 0f && !float.IsNaN(length))
						Vector3.Normalize(ref normal);
					WriteMemorySingle(memory, target, normal.X);
					WriteMemorySingle(memory, unchecked(target + 4), normal.Y);
					WriteMemorySingle(memory, unchecked(target + 8), normal.Z);
					target = unchecked(target + 12);
					extra = type - 3;
				}

				if (extra > 0)
				{
					double value = (double)memory.ReadUInt16(unchecked(first + 2)) * weight0 + (double)memory.ReadUInt16(unchecked(second + 2)) * weight1;
					value += (double)memory.ReadUInt16(unchecked(third + 2)) * weight2;
					int whole = FloatingPointMath.TruncateToInt32(value);
					memory.WriteUInt32(target, unchecked((uint)whole << 16) | memory.ReadUInt16(target));
					target = unchecked(target + 4);
					first = unchecked(first + 4);
					second = unchecked(second + 4);
					third = unchecked(third + 4);
					extra--;
				}

				if (extra > 0)
				{
					uint skip = unchecked((uint)extra * 4);
					target = unchecked(target + skip);
					first = unchecked(first + skip);
					second = unchecked(second + skip);
					third = unchecked(third + skip);
				}
			}

			if (remaining <= 0)
				return 1;
		}
	}

	private static uint StreamStart(INativeMemory memory, uint field) =>
		memory.ReadUInt32(memory.ReadUInt32(unchecked(memory.ReadUInt32(memory.ReadUInt32(field)) + 4)));

	private static double BlendSingles(INativeMemory memory, uint first, uint second, uint third, double weight0, double weight1, double weight2)
	{
		double sum = weight0 * ReadSingle(memory, first) + weight1 * ReadSingle(memory, second);
		return sum + weight2 * ReadSingle(memory, third);
	}

	private static void WriteMemorySingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, unchecked((uint)BitConverter.SingleToInt32Bits(value)));

	/// <summary>
	/// <c>0x00604694</c>: draws the object. Only objects in state 3 (+0x3C8) that pass the visibility check (vtable slot
	/// 0x24 with +0x3A0 and +0x3A4) and have +0x398 set are drawn. It pushes the view matrix (0x82DBAC) and searches the
	/// <see cref="MotionTableSize"/>-byte table at +0x3E0 (entries <see cref="MotionEntrySize"/> apart) for the first
	/// entry that is in use (+0), whose pairs +0x10/+0x14 and +0x184/+0x188 are not half set, that has +0x2F8, and whose
	/// byte +0xE and words +4..+0xC match the character's byte +0x30 and words +0x38..+0x40; a match is stored at +0x3E4,
	/// and with no match and no earlier entry it only pops the view matrix (0x82DAB0). Otherwise it begins the character
	/// draw (0x794548), sets bit 0 of <c>0x00AF034C</c>, pushes a matrix placed at +0x38 and turned by +0x60, applies the
	/// entry's motion +0x460, sets bit 0x80 of the body model's word +0xA (+0xF8), updates the model (0x7AA8C8), draws the
	/// body (layer matrix 0x3A, motion +0x2EC, model of list +0x420 at entry word +0xA), then the two attachments of lists
	/// +0x41C and +0x418 at entry word +0xC (layer matrix 0x3B, motion +0x178, inside 0x4E71A8/0x4E71C8; the second with
	/// the character), draws the effect as <see cref="DrawEffectLayers"/> does (pass 1) when the state is still 3 and the
	/// effect is ready, and finally pops the matrix, clears bit 0 of <c>0x00AF034C</c>, ends the character draw
	/// (0x794750), updates the shadow (0x779D4C with 0, 0) and pops the view matrix.
	/// </summary>
	/// <param name="instance">The native address of the object.</param>
	/// <param name="memory">Memory that holds the object, its tables, its character record and the render globals.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00604694)]
	public static void Draw(uint instance, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(unchecked(instance + 0x3C8)) != 3)
			return;
		if (host.CheckVisible(instance, memory.ReadUInt32(unchecked(instance + 0x3A0)), memory.ReadUInt32(unchecked(instance + 0x3A4))) == 0)
			return;
		if (memory.ReadUInt32(unchecked(instance + 0x398)) == 0)
			return;
		host.PushViewMatrix();
		uint entry = memory.ReadUInt32(unchecked(instance + MotionTableOffset));
		uint end = unchecked(entry + MotionTableSize);
		for (; entry < end; entry = unchecked(entry + MotionEntrySize))
		{
			if (MatchesMotionEntry(entry, memory.ReadUInt32(unchecked(instance + CharacterOffset)), memory))
				break;
		}

		if (entry == end)
		{
			if (memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) == 0)
			{
				host.PopViewMatrix();
				return;
			}
		}
		else
		{
			memory.WriteUInt32(unchecked(instance + MotionEntryOffset), entry);
		}

		host.BeginCharacterDraw(instance);
		memory.WriteUInt32(LightingModeFlagsAddress, memory.ReadUInt32(LightingModeFlagsAddress) | 1);
		host.PushMatrix();
		host.TranslateMatrix(0, unchecked(instance + PositionOffset));
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.ApplyMotion(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0x460));
		uint model = memory.ReadUInt32(unchecked(instance + 0xF8));
		memory.WriteUInt16(unchecked(model + 0xA), (ushort)(memory.ReadUInt16(unchecked(model + 0xA)) | 0x80));
		host.UpdateModel(instance);
		host.PushMatrixFrom(unchecked(memory.ReadUInt32(unchecked(instance + 0xE0)) + 0xE80));
		host.ApplyMotion(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0x2EC));
		int body = (short)memory.ReadUInt16(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0xA));
		host.DrawObject(memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(instance + ThirdMotionListOffset)) + (uint)body * 8 + 4)));
		host.PopMatrix();
		int attachment = (short)memory.ReadUInt16(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0xC));
		uint first = memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(instance + SecondMotionListOffset)) + (uint)attachment * 8 + 4));
		if (first != 0)
		{
			host.BeginOverlay();
			host.PushMatrixFrom(unchecked(memory.ReadUInt32(unchecked(instance + 0xE0)) + 0xEC0));
			host.ApplyMotion(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0x178));
			host.DrawObject(first);
			host.PopMatrix();
			host.EndOverlay();
			attachment = (short)memory.ReadUInt16(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0xC));
		}

		uint second = memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(instance + FirstMotionListOffset)) + (uint)attachment * 8 + 4));
		if (second != 0)
		{
			host.BeginOverlay();
			host.PushMatrixFrom(unchecked(memory.ReadUInt32(unchecked(instance + 0xE0)) + 0xEC0));
			host.ApplyMotion(unchecked(memory.ReadUInt32(unchecked(instance + MotionEntryOffset)) + 0x178));
			host.DrawAttachment(second, memory.ReadUInt32(unchecked(instance + CharacterOffset)));
			host.PopMatrix();
			host.EndOverlay();
		}

		if (memory.ReadUInt32(unchecked(instance + 0x3C8)) == 3)
		{
			uint effectId = memory.ReadUInt32(unchecked(instance + 0x43C));
			if (effectId != 0xFFFFFFFF && host.GetEffectState(effectId) == 1)
			{
				uint effect = host.GetEffect(memory.ReadUInt32(unchecked(instance + 0x43C)));
				if (effect != 0)
					DrawEffect(instance, effect, 1, memory, host);
			}
		}

		host.PopMatrix();
		memory.WriteUInt32(LightingModeFlagsAddress, memory.ReadUInt32(LightingModeFlagsAddress) & 0xFFFFFFFEu);
		host.EndCharacterDraw();
		host.UpdateShadow(instance, 0, 0);
		host.PopViewMatrix();
	}

	private static bool MatchesMotionEntry(uint entry, uint character, INativeMemory memory)
	{
		if (memory.ReadUInt32(entry) == 0)
			return false;
		if (memory.ReadUInt32(unchecked(entry + 0x14)) != 0 && memory.ReadUInt32(unchecked(entry + 0x10)) == 0)
			return false;
		if (memory.ReadUInt32(unchecked(entry + 0x188)) != 0 && memory.ReadUInt32(unchecked(entry + 0x184)) == 0)
			return false;
		if (memory.ReadUInt32(unchecked(entry + 0x2F8)) == 0)
			return false;
		if (memory.ReadByte(unchecked(entry + 0xE)) != memory.ReadByte(unchecked(character + 0x30)))
			return false;
		for (uint k = 0; k < 10; k += 2)
		{
			if (memory.ReadUInt16(unchecked(entry + 4 + k)) != memory.ReadUInt16(unchecked(character + 0x38 + k)))
				return false;
		}

		return true;
	}

	/// <summary>
	/// <c>0x00605304</c>: sets the object up from its spawn record (the first stack argument is unused): stores
	/// <see cref="TypeName"/> at +4, the NPC record (0x5D2890 on the spawn record) at +0x450 and its extra (0x5E5370 of
	/// record byte +0x2A) at +0x454, the color animation index (signed record byte +0x1B) at +0x45C, clears the motion
	/// state +0x4FC..+0x505, copies spawn byte +3 to +0x49D, picks the tint byte +0x49E (record byte +0x1C, or spawn byte +4
	/// without bit 0x40 when that is zero, plus bit 0x80 when 0x5D2FB0 returns zero), copies the spawn bytes +6..+0xB to
	/// +0x470, sets the color callback fields +0x444..+0x44C, the record's bytes +0x1F..+0x23 and four 0xFF bytes in
	/// +0x49A and +0x4F4..+0x4FB, clears +0x460..+0x46F and +0x484..+0x493, stores 19.0 at +0x458 and the kind (spawn byte
	/// +1) at +0x440 with its class (0x5E4DD0, 1 for kinds of <see cref="KindCount"/> or more) at +0x49F and the head node
	/// (record byte +0x24, 0xFFFF without a color animation or for such kinds) at +0x498, sets +0x4A0 to -1 and +0x4A4 to
	/// 0, then for kind 0 drops the color animation and otherwise clears <see cref="DrawFlags"/> and +0x494, and finally
	/// pushes a matrix, translates to the position (+0x38), rotates by +0x60, updates the body model (0x7AAB2C with +0xF8,
	/// 0 and +0xE0) and pops the matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="address">The native address of the object.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds the spawn record and the NPC record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605304)]
	public static void Setup(byte[] instance, uint address, uint spawnRecord, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 4, TypeName);
		uint record = host.GetNpcRecord(spawnRecord);
		Write(instance, NpcRecordOffset, record);
		Write(instance, 0x454, host.GetRecordExtra(memory.ReadByte(unchecked(record + 0x2A))));
		WriteHalf(instance, ColorAnimationOffset, (ushort)(sbyte)memory.ReadByte(unchecked(record + 0x1B)));
		Write(instance, 0x4FC, 0);
		WriteHalf(instance, 0x500, 0);
		WriteHalf(instance, 0x502, 0);
		instance[0x504] = 0;
		instance[0x505] = 0;
		instance[0x49D] = memory.ReadByte(unchecked(spawnRecord + 3));
		uint spawnFlag = host.GetSpawnFlag(spawnRecord);
		uint tint = memory.ReadByte(unchecked(record + 0x1C));
		if (tint == 0)
			tint = memory.ReadByte(unchecked(spawnRecord + 4)) & 0xBFu;
		instance[0x49E] = (byte)(spawnFlag == 0 ? tint | 0x80u : tint);
		Write(instance, 0x470, memory.ReadUInt32(unchecked(spawnRecord + 6)));
		WriteHalf(instance, 0x474, memory.ReadUInt16(unchecked(spawnRecord + 10)));
		Write(instance, 0x448, ColorCallback);
		Write(instance, 0x444, 0);
		Write(instance, 0x44C, 0);
		WriteHalf(instance, 0x49A, memory.ReadByte(unchecked(record + 0x1F)));
		instance[0x4F4] = memory.ReadByte(unchecked(record + 0x20));
		instance[0x4F8] = memory.ReadByte(unchecked(record + 0x21));
		instance[0x4F5] = memory.ReadByte(unchecked(record + 0x22));
		instance[0x4F9] = memory.ReadByte(unchecked(record + 0x23));
		instance[0x4F6] = 0xFF;
		instance[0x4FA] = 0xFF;
		instance[0x4F7] = 0xFF;
		instance[0x4FB] = 0xFF;
		instance.AsSpan(0x460, 0x10).Clear();
		Write(instance, 0x458, 0x41980000);
		instance.AsSpan(0x484, 0x10).Clear();
		uint kind = memory.ReadByte(unchecked(spawnRecord + 1));
		instance[KindMotionSetup.KindOffset] = (byte)kind;
		if (kind >= KindCount)
		{
			instance[0x49F] = 1;
			WriteHalf(instance, 0x498, 0xFFFF);
		}
		else
		{
			instance[0x49F] = (byte)host.GetKindClass(kind);
			if ((short)BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(ColorAnimationOffset)) == -1)
				WriteHalf(instance, 0x498, 0xFFFF);
			else
				WriteHalf(instance, 0x498, memory.ReadByte(unchecked(Read(instance, NpcRecordOffset) + 0x24)));
			kind = instance[KindMotionSetup.KindOffset];
		}

		Write(instance, 0x4A0, 0xFFFFFFFF);
		Write(instance, 0x4A4, 0);
		if (kind == 0)
		{
			WriteHalf(instance, ColorAnimationOffset, 0xFFFF);
		}
		else
		{
			DrawFlags = 0;
			Write(instance, ColorBlendOffset, 0);
		}

		host.PushMatrix();
		host.TranslateMatrix(0, unchecked(address + PositionOffset));
		host.RotateMatrixY(0, Read(instance, 0x60));
		host.UpdateBodyModel(address, Read(instance, 0xF8), 0, Read(instance, 0xE0));
		host.PopMatrix();
	}

	/// <summary>
	/// <c>0x00605544</c>: allocates the two ten-entry and one five-entry motion lists (+0x418, +0x41C, +0x420; 0x8581C5)
	/// and fills every entry with (0, <see cref="EmptyEntryValue"/>), sets +0x424 to 1 and the model (+0x34) to loader
	/// entry 0 (0x5B8610 on +0x3D0). Then, for the second, first and third lists in that order, when the model row
	/// (<see cref="MotionRows"/>, 44 bytes per model index from 0x4E6F24) gives a flag list (+0xC, +8, +0x10), each of
	/// the row's entries (signed word +0 for the first two lists, the word at -2 for the third; 0 counts as 1) becomes
	/// (1, the next loader entry from 1 on) for a nonzero flag or (0, 0) otherwise. +0x3D8 and +0x3D4 are cleared and
	/// +0x3DC receives the entry the character record selects (+0x40, +0x3E), with the third list's selection, or 0,
	/// as the final value.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory that holds the lists, the model rows, the flag lists and the character record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The model index of the last lookup (the original's <c>eax</c>).</returns>
	[Original(0x00605544)]
	public static int SetupMotionSlots(byte[] instance, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, FirstMotionListOffset, host.Allocate(0x50));
		Write(instance, SecondMotionListOffset, host.Allocate(0x50));
		Write(instance, ThirdMotionListOffset, host.Allocate(0x28));
		for (uint k = 0; k < 10; k++)
		{
			ClearMotionEntry(memory, unchecked(Read(instance, FirstMotionListOffset) + 8 * k));
			ClearMotionEntry(memory, unchecked(Read(instance, SecondMotionListOffset) + 8 * k));
		}

		for (uint k = 0; k < 5; k++)
			ClearMotionEntry(memory, unchecked(Read(instance, ThirdMotionListOffset) + 8 * k));
		uint row = unchecked(MotionRows + (uint)host.GetModelIndex(Read(instance, CharacterOffset)) * MotionRowSize);
		Write(instance, 0x424, 1);
		Write(instance, StandardNpc.ModelOffset, host.GetLoaderModel(Read(instance, 0x3D0), 0));
		int next = 1;
		uint list = Read(instance, SecondMotionListOffset);
		uint flags = memory.ReadUInt32(unchecked(row + 0xC));
		Write(instance, 0x3D8, 0);
		if (flags != 0)
		{
			FillMotionList(instance, memory, host, list, flags, MotionRowCount(memory, host, instance, 0), ref next);
			Write(instance, SelectedMotionOffset, SelectedEntry(memory, list, Read(instance, CharacterOffset) + 0x40));
		}

		list = Read(instance, FirstMotionListOffset);
		flags = memory.ReadUInt32(unchecked(row + 8));
		Write(instance, 0x3D4, 0);
		if (flags != 0)
		{
			FillMotionList(instance, memory, host, list, flags, MotionRowCount(memory, host, instance, 0), ref next);
			Write(instance, SelectedMotionOffset, SelectedEntry(memory, list, Read(instance, CharacterOffset) + 0x40));
		}

		list = Read(instance, ThirdMotionListOffset);
		flags = memory.ReadUInt32(unchecked(row + 0x10));
		Write(instance, SelectedMotionOffset, 0);
		if (flags != 0)
		{
			FillMotionList(instance, memory, host, list, flags, MotionRowCount(memory, host, instance, -2), ref next);
			Write(instance, SelectedMotionOffset, SelectedEntry(memory, list, Read(instance, CharacterOffset) + 0x3E));
		}

		return host.GetModelIndex(Read(instance, CharacterOffset));
	}

	/// <summary>
	/// <c>0x00604A34</c>: draws one layer of the object. Nothing happens when <paramref name="motion"/> is 0, its entry
	/// <paramref name="variant"/> is 0 or the object has no NPC record (+0x450). Otherwise it resets
	/// <see cref="NodeCounter"/>, selects the motion's texture list (+0x10, 0x81A9B8), pushes the layer matrix (entry
	/// <paramref name="layer"/>, or 0x31 for kind class 0xD, of the 0x40-byte matrices at +0xE0; 0x82D990), points the
	/// node callback globals at the object (<see cref="ActiveObject"/>, <see cref="ColorNode"/> from +0x498,
	/// <see cref="HighlightNodes"/> from record bytes +0x25..+0x27) and +0x4F0 at <see cref="NodeCallbackFunction"/>,
	/// begins the model draw (0x5CB0C8, 0x5CB158 with 1.0), sets the motion blend (0x5CB350) when +0x484 has bit
	/// 0x1000000 or 0x2000000, walks the variant's nodes with <see cref="WalkNodes"/> and <see cref="ModelDrawer"/>
	/// from a cleared <see cref="MatrixSaveCursor"/>, then clears the cursor, resets the render state (0x7A9044), ends
	/// the blend (0x66FAB8) when set, ends the model draw (0x5CB228, 0x5CB114), clears <see cref="DrawFlags"/> and
	/// +0x4F0, pops the matrix and clears <see cref="NodeCounter"/>.
	/// </summary>
	/// <param name="instance">The native address of the object.</param>
	/// <param name="motion">The native address of the motion's variant table (0 for none).</param>
	/// <param name="variant">The variant index.</param>
	/// <param name="layer">The layer matrix index.</param>
	/// <param name="memory">Memory that holds the object, the motion, the record and the nodes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00604A34)]
	public static void DrawLayer(uint instance, uint motion, int variant, int layer, INativeMemory memory, INpcPlayerCharHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (motion == 0 || memory.ReadUInt32(unchecked(motion + (uint)variant * 4)) == 0 || memory.ReadUInt32(unchecked(instance + NpcRecordOffset)) == 0)
			return;
		uint textures = memory.ReadUInt32(unchecked(motion + 0x10));
		NodeCounter = 0;
		host.SetTextureList(textures);
		if (memory.ReadByte(unchecked(instance + 0x49F)) == 0xD)
			layer = 0x31;
		host.PushMatrixFrom(unchecked(((uint)layer << 6) + memory.ReadUInt32(unchecked(instance + 0xE0))));
		ActiveObject = instance;
		ColorNode = (short)memory.ReadUInt16(unchecked(instance + 0x498));
		uint record = memory.ReadUInt32(unchecked(instance + NpcRecordOffset));
		HighlightNodes[0] = memory.ReadByte(unchecked(record + 0x25));
		HighlightNodes[1] = memory.ReadByte(unchecked(record + 0x26));
		memory.WriteUInt32(unchecked(instance + NodeCallbackOffset), NodeCallbackFunction);
		HighlightNodes[2] = memory.ReadByte(unchecked(record + 0x27));
		host.BeginModelDraw();
		host.SetModelAlpha(1.0f);
		uint flags = memory.ReadUInt32(unchecked(instance + 0x484));
		if ((flags & 0x3000000) != 0)
		{
			uint first = (flags & 0x1000000) != 0 ? memory.ReadByte(unchecked(instance + 0x505)) : 0u;
			uint second = (flags & 0x2000000) != 0 ? memory.ReadByte(unchecked(instance + 0x505)) : 0u;
			host.SetMotionBlend(first, second, (sbyte)memory.ReadByte(unchecked(instance + 0x504)));
		}

		uint root = memory.ReadUInt32(unchecked(motion + (uint)variant * 4));
		uint callback = memory.ReadUInt32(unchecked(instance + NodeCallbackOffset));
		MatrixSaveCursor = 0;
		WalkNodes(root, callback, ModelDrawer, memory, host);
		MatrixSaveCursor = 0;
		host.ResetRenderState();
		if ((memory.ReadUInt32(unchecked(instance + 0x484)) & 0x3000000) != 0)
			host.EndMotionBlend();
		host.FinishModelDraw();
		host.EndModelDraw();
		DrawFlags = 0;
		memory.WriteUInt32(unchecked(instance + NodeCallbackOffset), 0);
		host.PopMatrix();
		NodeCounter = 0;
	}

	private static void ClearMotionEntry(INativeMemory memory, uint entry)
	{
		memory.WriteUInt32(entry, 0);
		memory.WriteUInt32(unchecked(entry + 4), EmptyEntryValue);
	}

	private static int MotionRowCount(INativeMemory memory, INpcPlayerCharHost host, byte[] instance, int offset)
	{
		uint row = unchecked(MotionRows + (uint)host.GetModelIndex(Read(instance, CharacterOffset)) * MotionRowSize);
		int count = (short)memory.ReadUInt16(unchecked(row + (uint)offset));
		return count == 0 ? 1 : count;
	}

	private static void FillMotionList(byte[] instance, INativeMemory memory, INpcPlayerCharHost host, uint list, uint flags, int count, ref int next)
	{
		for (int k = 0; k < count; k++)
		{
			uint entry = unchecked(list + 8 * (uint)k);
			if (memory.ReadUInt32(unchecked(flags + 4 * (uint)k)) == 0)
			{
				memory.WriteUInt32(entry, 0);
				memory.WriteUInt32(unchecked(entry + 4), 0);
				continue;
			}

			memory.WriteUInt32(entry, 1);
			memory.WriteUInt32(unchecked(entry + 4), host.GetLoaderModel(Read(instance, 0x3D0), next++));
		}
	}

	private static uint SelectedEntry(INativeMemory memory, uint list, uint selector) =>
		memory.ReadUInt32(unchecked(list + (uint)(short)memory.ReadUInt16(selector) * 8 + 4));

	private static void SaveMatrix(INpcPlayerCharHost host)
	{
		if (MatrixSaveCursor == 0)
			return;
		host.SaveMatrix(MatrixSaveCursor);
		MatrixSaveCursor = unchecked(MatrixSaveCursor + 0x40);
	}

	private static double ReadSingle(INativeMemory memory, uint address) => BitConverter.Int32BitsToSingle((int)memory.ReadUInt32(address));

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);

	private static void WriteHalf(byte[] instance, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(offset), value);

	private static void WriteSingle(Span<byte> instance, int offset, double value) =>
		BinaryPrimitives.WriteInt32LittleEndian(instance[offset..], BitConverter.SingleToInt32Bits((float)value));
}

/// <summary>The callees of the player-character NPC object.</summary>
public interface INpcPlayerCharHost : IStandardNpcHost
{
	/// <summary>0x00814298: plays a sound at a position (cdecl).</summary>
	/// <param name="soundId">The sound.</param>
	/// <param name="position">The native address of the position.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <returns>The call's <c>eax</c>.</returns>
	uint PlaySound(int soundId, uint position, uint argument2, uint argument3);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes and returns the address, or 0.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The address.</returns>
	uint Allocate(uint size);

	/// <summary>0x005B9910: loads a file by name into a buffer.</summary>
	/// <param name="name">The file name address.</param>
	/// <param name="buffer">The buffer.</param>
	void LoadFile(uint name, uint buffer);

	/// <summary>0x005B7A84: constructs a motion loader (thiscall on the loader, five arguments).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="count">The entry count.</param>
	/// <param name="descriptor">The motion descriptor.</param>
	/// <param name="argument3">The third argument.</param>
	/// <param name="argument4">The fourth argument.</param>
	/// <param name="argument5">The fifth argument.</param>
	void ConstructMotionLoader(uint loader, uint count, uint descriptor, uint argument3, uint argument4, uint argument5);

	/// <summary>0x0082E940: allocates the motion buffer.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The address.</returns>
	uint AllocateMotionBuffer(uint size);

	/// <summary>0x004E6F24: the model index of a character record.</summary>
	/// <param name="character">The character record address.</param>
	/// <returns>The model index.</returns>
	int GetModelIndex(uint character);

	/// <summary>0x005BA3F4: loads a motion file into a buffer.</summary>
	/// <param name="name">The file name address.</param>
	/// <param name="buffer">The buffer.</param>
	/// <param name="output">The output block address.</param>
	/// <param name="flags">The flags (0).</param>
	/// <returns>The call's result.</returns>
	uint LoadMotionFile(uint name, uint buffer, uint output, uint flags);

	/// <summary>0x00830B74: translates the current matrix (ecx 0).</summary>
	/// <param name="x">The X offset.</param>
	/// <param name="y">The Y offset.</param>
	/// <param name="z">The Z offset.</param>
	void Translate(float x, float y, float z);

	/// <summary>0x005E4AC8: the color animation record of an index.</summary>
	/// <param name="index">The index.</param>
	/// <returns>The record address.</returns>
	uint GetColorAnimation(int index);

	/// <summary>0x0082D710: applies a constant material color.</summary>
	/// <param name="color">The 16-byte color.</param>
	void SetMaterialColor(ReadOnlySpan<byte> color);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00831650: saves the current matrix (ecx = destination).</summary>
	/// <param name="destination">The destination address.</param>
	void SaveMatrix(uint destination);

	/// <summary>0x0082D838: translates the current matrix by a vector (ecx = vector).</summary>
	/// <param name="vector">The vector address.</param>
	void TranslateBy(uint vector);

	/// <summary>0x00830DF8: rotates the current matrix by Euler angles (ecx = angles, edx = alternate order flag).</summary>
	/// <param name="angles">The angles address.</param>
	/// <param name="alternateOrder">The node's flag 0x20 (0 or 0x20).</param>
	void RotateBy(uint angles, uint alternateOrder);

	/// <summary>0x00831290: scales the current matrix (ecx = scale vector).</summary>
	/// <param name="scale">The scale address.</param>
	void ScaleBy(uint scale);

	/// <summary>Calls a node walk callback (cdecl, one argument).</summary>
	/// <param name="function">The callback address.</param>
	/// <param name="argument">The node or model address.</param>
	void CallNodeCallback(uint function, uint argument);

	/// <summary>The object's vtable slot 0x24 (thiscall, two arguments): whether it is in draw range.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument0">The dword at +0x3A0.</param>
	/// <param name="argument1">The dword at +0x3A4.</param>
	/// <returns>Nonzero when visible.</returns>
	uint CheckVisible(uint instance, uint argument0, uint argument1);

	/// <summary>0x005D783C: the state of an effect id.</summary>
	/// <param name="effectId">The effect id.</param>
	/// <returns>The state (1 when ready).</returns>
	uint GetEffectState(uint effectId);

	/// <summary>0x005D7AF0: the effect of an id.</summary>
	/// <param name="effectId">The effect id.</param>
	/// <returns>The effect address, or 0.</returns>
	uint GetEffect(uint effectId);

	/// <summary>0x007A94A0: begins an effect pass.</summary>
	/// <param name="mode">The pass mode.</param>
	void BeginEffectPass(int mode);

	/// <summary>0x00604EF8: applies the kind motion setup (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="effect">The effect.</param>
	void ApplyKindMotion(uint instance, uint effect);

	/// <summary>0x00604A34: draws a model layer (thiscall, three arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="effect">The effect.</param>
	/// <param name="variant">The variant.</param>
	/// <param name="layer">The layer.</param>
	void DrawLayer(uint instance, uint effect, int variant, int layer);

	/// <summary>0x005D2890: the NPC record of a spawn record (thiscall on the spawn record).</summary>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <returns>The NPC record address.</returns>
	uint GetNpcRecord(uint spawnRecord);

	/// <summary>0x005E5370: the extra data of a record byte.</summary>
	/// <param name="value">The record byte +0x2A.</param>
	/// <returns>The extra data.</returns>
	uint GetRecordExtra(uint value);

	/// <summary>0x005D2FB0: the spawn record's flag (thiscall on the spawn record).</summary>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <returns>The flag (zero adds bit 0x80 to the tint).</returns>
	uint GetSpawnFlag(uint spawnRecord);

	/// <summary>0x005E4DD0: the class of a kind (only the low byte is used).</summary>
	/// <param name="kind">The kind.</param>
	/// <returns>The class.</returns>
	uint GetKindClass(uint kind);

	/// <summary>0x008316B4: translates a matrix (ecx, 0 for the current one) by a vector (edx).</summary>
	/// <param name="matrix">The matrix address, or 0.</param>
	/// <param name="vector">The vector address.</param>
	void TranslateMatrix(uint matrix, uint vector);

	/// <summary>0x0082D8BC: rotates a matrix (ecx, 0 for the current one) around Y by an angle (edx).</summary>
	/// <param name="matrix">The matrix address, or 0.</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x007AAB2C: updates the body model (thiscall, three arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument0">The dword at +0xF8.</param>
	/// <param name="argument1">0.</param>
	/// <param name="argument2">The dword at +0xE0.</param>
	void UpdateBodyModel(uint instance, uint argument0, uint argument1, uint argument2);

	/// <summary>0x007A9044: resets the render state.</summary>
	void ResetRenderState();

	/// <summary>0x0081A9B8: selects a texture list.</summary>
	/// <param name="textures">The texture list.</param>
	void SetTextureList(uint textures);

	/// <summary>0x0082D990: pushes the matrix stack and loads a matrix (ecx = matrix).</summary>
	/// <param name="matrix">The matrix address.</param>
	void PushMatrixFrom(uint matrix);

	/// <summary>0x005CB0C8: begins a model draw.</summary>
	void BeginModelDraw();

	/// <summary>0x005CB158: sets the model alpha.</summary>
	/// <param name="alpha">The alpha.</param>
	void SetModelAlpha(float alpha);

	/// <summary>0x005CB350: sets the motion blend.</summary>
	/// <param name="first">Byte +0x505 when bit 0x1000000 of +0x484 is set, else 0.</param>
	/// <param name="second">Byte +0x505 when bit 0x2000000 of +0x484 is set, else 0.</param>
	/// <param name="mode">The signed byte +0x504.</param>
	void SetMotionBlend(uint first, uint second, int mode);

	/// <summary>0x0066FAB8: ends the motion blend.</summary>
	void EndMotionBlend();

	/// <summary>0x005CB228: finishes a model draw.</summary>
	void FinishModelDraw();

	/// <summary>0x005CB114: ends a model draw.</summary>
	void EndModelDraw();

	/// <summary>0x007A94B0: finishes the effect pass.</summary>
	void FinishEffectPass();

	/// <summary>0x0082DBAC: pushes the view matrix.</summary>
	void PushViewMatrix();

	/// <summary>0x0082DAB0: pops the view matrix.</summary>
	void PopViewMatrix();

	/// <summary>0x00794548: begins a character draw (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void BeginCharacterDraw(uint instance);

	/// <summary>0x00794750: ends a character draw.</summary>
	void EndCharacterDraw();

	/// <summary>0x00829CC8: applies a motion (ecx = motion).</summary>
	/// <param name="motion">The motion address.</param>
	void ApplyMotion(uint motion);

	/// <summary>0x007AA8C8: updates the object's model (ecx = object).</summary>
	/// <param name="instance">The object.</param>
	void UpdateModel(uint instance);

	/// <summary>0x006926E8: draws an object model (cdecl).</summary>
	/// <param name="model">The model.</param>
	void DrawObject(uint model);

	/// <summary>0x004E71A8: begins an attachment overlay.</summary>
	void BeginOverlay();

	/// <summary>0x004E71C8: ends an attachment overlay.</summary>
	void EndOverlay();

	/// <summary>0x004E7010: draws an attachment model for a character (cdecl).</summary>
	/// <param name="model">The model.</param>
	/// <param name="character">The character record.</param>
	void DrawAttachment(uint model, uint character);

	/// <summary>0x00779D4C: updates the object's shadow (thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void UpdateShadow(uint instance, uint first, uint second);
}
