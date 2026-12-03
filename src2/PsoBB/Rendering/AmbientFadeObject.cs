using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Rendering;

/// <summary>
/// The ambient fade object (vtable <c>0x00B24950</c>), derived from the fade base (vtable <c>0x00B06F88</c>, constructor
/// <c>0x0057946C</c>, destructor <c>0x00579464</c>) whose fade level and color live at +4..+0x10: its constructor,
/// destructors and the draw-begin slot that swaps the ambient color in (the matching restore is slot 7, <c>0x006112E0</c>).
/// </summary>
public static partial class AmbientFadeObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24950;

	/// <summary>The offset of the ambient color (four floats) whose address the draw-begin slot passes to <c>0x0082D710</c>.</summary>
	public const int AmbientColorOffset = 4;

	/// <summary>The render flags global (<c>0x00AF034C</c>).</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The first render state global saved by the draw-begin slot.</summary>
	public const uint RenderStateA = 0x00AF0360;

	/// <summary>The second render state global saved by the draw-begin slot.</summary>
	public const uint RenderStateB = 0x00AF0364;

	/// <summary>The ambient color globals (four dwords, <c>0x00AF0370</c>..<c>0x00AF037C</c>).</summary>
	public const uint AmbientColor = 0x00AF0370;

	/// <summary>The save cell for <see cref="RenderFlags"/>.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The save cell for <see cref="RenderStateA"/>.</summary>
	public const uint SavedRenderStateA = 0x00AAB504;

	/// <summary>The save cell for <see cref="RenderStateB"/>.</summary>
	public const uint SavedRenderStateB = 0x00AAB500;

	/// <summary>The save cells for <see cref="AmbientColor"/> (four dwords, <c>0x00AAB508</c>..<c>0x00AAB514</c>).</summary>
	public const uint SavedAmbientColor = 0x00AAB508;

	/// <summary>The bits the draw-begin slot sets in <see cref="RenderFlags"/>.</summary>
	public const uint DrawFlags = 0x8021;

	/// <summary>
	/// The <c>0x0061120C</c> constructor: runs the fade base constructor (<c>0x0057946C</c>), stores <see cref="Vtable"/> and
	/// runs the reset step <c>0x00611408</c>. The original returns the object.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="constructBase">The fade base constructor <c>0x0057946C</c>.</param>
	/// <param name="reset">The reset step <c>0x00611408</c> (thiscall).</param>
	[Original(0x0061120C)]
	public static void Construct(byte[] instance, Action<byte[]> constructBase, Action<byte[]> reset)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(reset);
		constructBase(instance);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		reset(instance);
	}

	/// <summary>The <c>0x006111BC</c> destructor: restores <see cref="Vtable"/> and runs the fade base destructor <c>0x00579464</c>.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="destroyBase">The fade base destructor <c>0x00579464</c>.</param>
	[Original(0x006111BC)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00611198</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x00857E98</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The fade base destructor <c>0x00579464</c>.</param>
	/// <param name="free">The deallocator <c>0x00857E98</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/> (the original's <c>eax</c>).</returns>
	[Original(0x00611198)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Action<byte[]> destroyBase, Func<byte[], uint> free)
	{
		ArgumentNullException.ThrowIfNull(free);
		Destroy(instance, destroyBase);
		return (flags & 1) != 0 ? free(instance) : flags;
	}

	/// <summary>
	/// Vtable slot 6 (<c>0x00611264</c>), the draw-begin step: saves <see cref="RenderFlags"/>, <see cref="RenderStateA"/>,
	/// <see cref="RenderStateB"/> and the four <see cref="AmbientColor"/> dwords into their save cells, sets
	/// <see cref="DrawFlags"/> in <see cref="RenderFlags"/>, loads the ambient color from the object's +4 (<c>0x0082D710</c>)
	/// and sets render state <c>1</c>/<c>4</c> (<c>0x00836248</c>, fastcall with <c>ecx = 1</c>, <c>edx = 4</c> and the
	/// stack arguments <c>5, 0</c>).
	/// </summary>
	/// <param name="instanceAddress">The native address of the object.</param>
	/// <param name="memory">Native memory holding the render globals and their save cells.</param>
	/// <param name="setAmbient">The ambient color loader <c>0x0082D710</c> (address of four floats).</param>
	/// <param name="setRenderState">The render state routine <c>0x00836248</c> (ecx, edx, first and second stack argument).</param>
	/// <returns>The render state routine's result (the original's <c>eax</c>).</returns>
	[Original(0x00611264)]
	public static uint BeginDraw(uint instanceAddress, INativeMemory memory, Action<uint> setAmbient, Func<uint, uint, uint, uint, uint> setRenderState)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(setAmbient);
		ArgumentNullException.ThrowIfNull(setRenderState);
		uint flags = memory.ReadUInt32(RenderFlags);
		memory.WriteUInt32(SavedRenderFlags, flags);
		memory.WriteUInt32(SavedRenderStateA, memory.ReadUInt32(RenderStateA));
		memory.WriteUInt32(SavedRenderStateB, memory.ReadUInt32(RenderStateB));
		for (uint i = 0; i < 4; i++)
		{
			memory.WriteUInt32(SavedAmbientColor + 4 * i, memory.ReadUInt32(AmbientColor + 4 * i));
		}
		memory.WriteUInt32(RenderFlags, flags | DrawFlags);
		setAmbient(unchecked(instanceAddress + AmbientColorOffset));
		return setRenderState(1, 4, 5, 0);
	}
}
