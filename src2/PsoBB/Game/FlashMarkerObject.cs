using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the flash marker field object (vtable <c>0x00B31458</c>): a two-part model with a flash element at +0xF0.</summary>
public interface IFlashMarkerHost : INativeObjectHost
{
	/// <summary>Calls the vtable slot target <paramref name="function"/> with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The slot's function address.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x006DC358 (cdecl): the build mode; zero outside the build mode.</summary>
	/// <returns>The build mode word.</returns>
	uint GetBuildMode();

	/// <summary>0x0057725C (thiscall, one argument, ret 4): steps the flash element against a position; non-zero when it fired.</summary>
	/// <param name="element">The flash element (<c>ecx</c>).</param>
	/// <param name="position">The address of the position vector.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint StepFlashElement(uint element, uint position);

	/// <summary>0x0057713C (thiscall): constructs the flash element.</summary>
	/// <param name="element">The flash element.</param>
	void ConstructFlashElement(uint element);

	/// <summary>0x0057739C (thiscall): starts the flash element.</summary>
	/// <param name="element">The flash element.</param>
	void StartFlashElement(uint element);

	/// <summary>0x0066E2E8 (thiscall, one argument, ret 4): the field entity base constructor, given the parent task.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B9A88 (thiscall, two arguments, ret 8): initializes the collider set from a template table.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54 (thiscall): registers the object in the field entity table.</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x00829CC8 (thiscall): makes a texture list current.</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838 (thiscall): translates the matrix stack head by a vector.</summary>
	/// <param name="vector">The vector's address (<c>ecx</c>).</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the stack head.</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the horizontal axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the stack head.</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x005B8610 (thiscall on the archive, one argument): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x00831758 (thiscall): draws a model.</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x00829DE0 (thiscall): releases the contents of a texture list.</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextureBinding(uint textures);

	/// <summary>0x0082E960 (cdecl, one argument): frees a texture list.</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8 (thiscall, one argument, ret 4): the model archive's deleting destructor.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008581C5 (cdecl): allocates <paramref name="size"/> bytes (operator new); zero on failure.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint AllocateModelMemory(int size);

	/// <summary>0x005B7A84 (thiscall, five arguments, ret 0x14): constructs the model archive from a descriptor.</summary>
	/// <param name="archive">The archive allocation.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The descriptor's address.</param>
	/// <param name="argument3">The third argument.</param>
	/// <param name="argument4">The fourth argument.</param>
	/// <param name="argument5">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5);

	/// <summary>0x008009DC (cdecl, one argument): loads the texture archive named at <paramref name="name"/> and returns its texture list.</summary>
	/// <param name="name">The name string's address.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00830AA0 (ecx 0, point in <c>edx</c>, destination pushed, ret 4): transforms a point by the matrix-stack head into <paramref name="destination"/>.</summary>
	/// <param name="point">The address of the point.</param>
	/// <param name="destination">Receives the three transformed floats.</param>
	void TransformPoint(uint point, Span<float> destination);

	/// <summary>0x0082F09C (ecx 0, vector in <c>edx</c>, output pushed, ret 4): projects a vector to the screen into <paramref name="output"/>.</summary>
	/// <param name="vector">The vector.</param>
	/// <param name="output">Receives the three projected floats.</param>
	void ProjectPoint(ReadOnlySpan<float> vector, Span<float> output);

	/// <summary>0x0078EA2C (cdecl, two arguments): the squared distance between two position records, returned in <c>st(0)</c>.</summary>
	/// <param name="first">The first record's address.</param>
	/// <param name="second">The second record's address.</param>
	/// <returns>The squared distance.</returns>
	float SquaredDistance(uint first, uint second);
}

/// <summary>
/// The flash marker field object (vtable <c>0x00B31458</c>, 0x10C bytes): two models of the shared archive posed at its
/// position and its offset position, with a flash element at +0xF0 that fires while the object is drawn.
/// </summary>
public static class FlashMarkerObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B31458;

	/// <summary>The global holding the shared texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F678;

	/// <summary>The global holding the shared model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F67C;

	/// <summary>The first tuning float (1.0).</summary>
	public const uint TuningFirstGlobal = 0x00A8F66C;

	/// <summary>The second tuning float (8.0).</summary>
	public const uint TuningSecondGlobal = 0x00A8F670;

	/// <summary>The third tuning float (1.5).</summary>
	public const uint TuningThirdGlobal = 0x00A8F674;

	/// <summary>The global holding the task list the objects are created under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the local player slot record's pointer.</summary>
	public const uint PlayerGlobal = 0x00A48A54;

	/// <summary>The offset, in the player record, of the position the view check measures against.</summary>
	public const uint PlayerPositionOffset = 0x178;

	/// <summary>The offset of the flash element.</summary>
	public const uint FlashOffset = 0xF0;

	/// <summary>The object's size.</summary>
	public const int Size = 0x10C;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the second (offset) position vector.</summary>
	public const uint OffsetPositionOffset = 0xC0;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C78B8;

	/// <summary>The model archive descriptor.</summary>
	public const uint ArchiveDescriptor = 0x009C78A0;

	/// <summary>The texture archive name.</summary>
	public const uint TextureName = 0x00936DFC;

	/// <summary>The global holding the type word stored at +4.</summary>
	public const uint TypeGlobal = 0x009C78B0;

	/// <summary>The float above which the first view check holds.</summary>
	public const uint ViewLimitGlobal = 0x00936D5C;

	/// <summary>The float the view check divides its range by.</summary>
	public const uint ViewDivisorGlobal = 0x00936D60;

	/// <summary>The camera vector the view check offsets the position with.</summary>
	public const uint CameraVectorGlobal = 0x00A489E8;

	/// <summary>The first screen limit (signed word).</summary>
	public const uint ScreenLimitFirstGlobal = 0x00A48A4C;

	/// <summary>The second screen limit (signed word).</summary>
	public const uint ScreenLimitSecondGlobal = 0x009ACB68;

	/// <summary>
	/// The <c>0x00651644</c> draw: when the virtual at +0x24 (called with 400.0 and 200.0) accepts, steps the flash element
	/// (outside the build mode) and draws model 0 at the offset position (+0xC0) and model 1 at the position (+0x38), each
	/// turned by the angles at +0x60 and +0x5C, firing the flash element's virtuals at +0x18 before and +0x1C after the
	/// draw when the step fired.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651644)]
	public static void Draw(uint instance, INativeMemory memory, IFlashMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, ReadSlot(memory, instance, 0x24), [0x43C80000, 0x43480000]) == 0)
		{
			return;
		}
		uint element = unchecked(instance + FlashOffset);
		uint fired = 0;
		if (host.GetBuildMode() == 0)
		{
			fired = host.StepFlashElement(element, unchecked(instance + PositionOffset));
			if (fired != 0)
			{
				host.CallVirtual(element, ReadSlot(memory, element, 0x18), []);
			}
		}
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.BindTextures(textures);
		}
		DrawPart(instance, unchecked(instance + OffsetPositionOffset), 0, memory, host);
		DrawPart(instance, unchecked(instance + PositionOffset), 1, memory, host);
		if (fired != 0)
		{
			host.CallVirtual(element, ReadSlot(memory, element, 0x1C), []);
		}
	}

	private static void DrawPart(uint instance, uint position, int index, INativeMemory memory, IFlashMarkerHost host)
	{
		host.PushMatrix();
		host.TranslateMatrix(position);
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.RotateMatrixX(0, memory.ReadUInt32(unchecked(instance + 0x5C)));
		host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index));
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00651734</c> resource release: with a texture list, releases and frees it and clears the global; with an archive,
	/// runs its deleting destructor (flags 1) and clears the global.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651734)]
	public static void ReleaseResources(INativeMemory memory, IFlashMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextureBinding(textures);
			host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The <c>0x00651778</c> factory: allocates the object (<c>0x10C</c> bytes), runs the entity base constructor under the
	/// parent task, stores the vtable, constructs the flash element, stores the type word (+4) and runs the virtual at +0x14
	/// with <paramref name="spawn"/>. It then copies the position to +0xC0 and +0xB4, sets 100.0 at +0xB0, clamps the count at
	/// +0x88 to 1..4 into +0xDC, fills the ids +0xCC with +0x84 plus the index, derives the flag word (+0xE0) and the step
	/// (+0xE8, the float at +0x68 over the count), starts the flash element, initializes the colliders, sets bit 30 of the
	/// flags (+0x30) and registers the entity. It returns <c>0</c> when the allocation fails.
	/// </summary>
	/// <param name="spawn">The spawn record's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or <c>0</c>.</returns>
	[Original(0x00651778)]
	public static uint Create(uint spawn, INativeMemory memory, IFlashMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
		{
			return 0;
		}
		host.ConstructEntityBase(instance, memory.ReadUInt32(ParentGlobal));
		uint element = unchecked(instance + FlashOffset);
		memory.WriteUInt32(instance, Vtable);
		host.ConstructFlashElement(element);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		host.CallVirtual(instance, ReadSlot(memory, instance, 0x14), [spawn]);
		uint x = memory.ReadUInt32(unchecked(instance + 0x38));
		uint y = memory.ReadUInt32(unchecked(instance + 0x3C));
		uint z = memory.ReadUInt32(unchecked(instance + 0x40));
		memory.WriteUInt32(unchecked(instance + 0xC0), x);
		memory.WriteUInt32(unchecked(instance + 0xC4), y);
		memory.WriteUInt32(unchecked(instance + 0xB0), 0x42C80000);
		memory.WriteUInt32(unchecked(instance + 0xC8), z);
		memory.WriteUInt32(unchecked(instance + 0xB4), x);
		int count = unchecked((int)memory.ReadUInt32(unchecked(instance + 0x88)));
		memory.WriteUInt32(unchecked(instance + 0xB8), y);
		memory.WriteUInt32(unchecked(instance + 0xBC), z);
		if (!(count > 1))
		{
			count = 1;
		}
		if (!(count < 4))
		{
			count = 4;
		}
		memory.WriteUInt32(unchecked(instance + 0xDC), unchecked((uint)count));
		for (int index = 0; index < unchecked((int)memory.ReadUInt32(unchecked(instance + 0xDC))); index++)
		{
			memory.WriteUInt32(unchecked(instance + 0xCC + 4 * (uint)index), unchecked(memory.ReadUInt32(unchecked(instance + 0x84)) + (uint)index));
		}
		memory.WriteUInt32(unchecked(instance + 0xE0), memory.ReadUInt32(unchecked(instance + 0x8C)) != 0 ? 0x08000000u : 0u);
		float step = (float)((double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(unchecked(instance + 0x68))) / (double)count);
		memory.WriteUInt32(unchecked(instance + 0xE8), BitConverter.SingleToUInt32Bits(step));
		memory.WriteUInt32(unchecked(instance + 0xE4), 0);
		memory.WriteUInt32(unchecked(instance + 0xEC), memory.ReadUInt32(unchecked(instance + 0x6C)));
		host.StartFlashElement(element);
		host.InitializeColliders(instance, ColliderTable, 1);
		memory.WriteUInt32(unchecked(instance + 0x30), memory.ReadUInt32(unchecked(instance + 0x30)) | 0x40000000);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>
	/// The <c>0x00651934</c> view check (thiscall, two floats, ret 8): transforms the offset position (+0xC0) and measures the
	/// squared distance of the position (+0x38) to the local player's record; <c>1</c> when <paramref name="second"/> squared
	/// exceeds it. Otherwise <c>0</c> when <paramref name="second"/> over the divisor plus the transformed depth exceeds the limit
	/// or minus <paramref name="first"/> exceeds the depth; else the position is offset by the camera vector scaled by
	/// <paramref name="second"/> (added when the transformed x is below the limit, subtracted otherwise), projected, and the
	/// projected x is compared with the limit or with the sum of the two screen limit words.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when in view, else <c>0</c>.</returns>
	[Original(0x00651934)]
	public static uint IsInView(uint instance, float first, float second, INativeMemory memory, IFlashMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<float> view = stackalloc float[3];
		Span<float> projected = stackalloc float[3];
		host.TransformPoint(unchecked(instance + OffsetPositionOffset), view);
		float distance = host.SquaredDistance(unchecked(instance + PositionOffset), unchecked(memory.ReadUInt32(PlayerGlobal) + PlayerPositionOffset));
		if ((double)second * second > distance)
		{
			return 1;
		}
		double limit = ReadSingle(memory, ViewLimitGlobal);
		double divisor = ReadSingle(memory, ViewDivisorGlobal);
		if ((double)second / divisor + view[2] > limit)
		{
			return 0;
		}
		if (-(double)first > view[2])
		{
			return 0;
		}
		float cameraX = ReadSingle(memory, CameraVectorGlobal);
		float cameraY = ReadSingle(memory, CameraVectorGlobal + 4);
		float cameraZ = ReadSingle(memory, CameraVectorGlobal + 8);
		float x = ReadSingle(memory, unchecked(instance + PositionOffset));
		float y = ReadSingle(memory, unchecked(instance + PositionOffset + 4));
		float z = ReadSingle(memory, unchecked(instance + PositionOffset + 8));
		if (limit > view[0])
		{
			view[0] = (float)((double)cameraX * second + x);
			view[1] = (float)((double)cameraY * second + y);
			view[2] = (float)((double)cameraZ * second + z);
			host.ProjectPoint(view, projected);
			return (double)projected[0] >= ReadSingle(memory, ViewLimitGlobal) ? 1u : 0u;
		}
		view[0] = (float)(-(double)cameraX * second + x);
		view[1] = (float)(-(double)cameraY * second + y);
		view[2] = (float)(-(double)cameraZ * second + z);
		host.ProjectPoint(view, projected);
		int screen = (short)memory.ReadUInt16(ScreenLimitFirstGlobal) + (short)memory.ReadUInt16(ScreenLimitSecondGlobal);
		return (double)screen >= projected[0] ? 1u : 0u;
	}

	/// <summary>The <c>0x00651AA4</c> tuning initializer: stores 1.0, 8.0 and 1.5 in the three tuning globals.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00651AA4)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x00651AC4</c> resource load: allocates a model archive (0x440 bytes), constructs it from the descriptor with kind
	/// 5 (skipped on a failed allocation), stores it in <see cref="ArchiveGlobal"/>, then loads the texture archive and stores
	/// its list in <see cref="TexturesGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list.</returns>
	[Original(0x00651AC4)]
	public static uint LoadResources(INativeMemory memory, IFlashMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateModelMemory(0x440);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 5, ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint textures = host.LoadTextureArchive(TextureName);
		memory.WriteUInt32(TexturesGlobal, textures);
		return textures;
	}

	private static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot));

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
