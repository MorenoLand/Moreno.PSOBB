using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The pieces shared by the Estlla, Farlla and Golla photon blast objects: the x87 compare outcomes, the destructor shape and the draw sequence that Estlla (<c>0x006808F8</c>) and Farlla (<c>0x00681240</c>)
/// run with different fields.
/// </summary>
internal static class PhotonBlastObjectSupport
{
	/// <summary>The render state words the draw saves, in the order of their save cells (<c>0x00AAB500</c>..<c>0x00AAB518</c>).</summary>
	private const uint RenderFlags = 0x00AF034C;
	private const uint RenderWordA = 0x00AF0360;
	private const uint RenderWordB = 0x00AF0364;
	private const uint RenderWordC = 0x00AF0370;
	private const uint RenderWordD = 0x00AF0374;
	private const uint RenderWordE = 0x00AF0378;
	private const uint RenderWordF = 0x00AF037C;
	private const uint SaveWordB = 0x00AAB500;
	private const uint SaveWordA = 0x00AAB504;
	private const uint SaveWordC = 0x00AAB508;
	private const uint SaveWordD = 0x00AAB50C;
	private const uint SaveWordE = 0x00AAB510;
	private const uint SaveWordF = 0x00AAB514;
	private const uint SaveFlags = 0x00AAB518;

	/// <summary>The render flag bits the draw ORs in.</summary>
	private const uint DrawFlagBits = 0x00200820;

	/// <summary>Reads a float.</summary>
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The bits of a float.</summary>
	public static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

	/// <summary>The outcome of <c>fcom; fnstsw; sahf; je</c>: set when the operands are equal or unordered.</summary>
	public static bool CompareEqual(double first, double second) => !(first < second) && !(first > second);

	/// <summary>The outcome of <c>fcom; fnstsw; sahf; jbe</c>: set unless the first operand is greater.</summary>
	public static bool CompareBelowOrEqual(double first, double second) => !(first > second);

	/// <summary>The destructor shared by Farlla and Golla: stores the vtable, runs the vtable slot 13 function, the second teardown step, removes the object from the entity table, releases the colliders and runs the base destructor.</summary>
	public static void Destroy(uint instance, uint vtable, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.RunTeardownSlot(memory.ReadUInt32(vtable + 0x34), instance);
		host.ReleaseLinkedEffects(instance);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBlastBase(instance);
	}

	/// <summary>The draw of Estlla and Farlla: with the enable word (<paramref name="enableOffset"/>) set, draws the model of <paramref name="modelGlobal"/> and the object's body with the render words saved and restored around it.</summary>
	public static void Draw(uint instance, uint enableOffset, uint modelGlobal, uint colorOffset, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		if (memory.ReadUInt32(instance + enableOffset) == 0)
			return;
		host.ShiftTextureOffsets(memory.ReadUInt32(modelGlobal), (short)memory.ReadUInt16(instance + 0x14C), 0);
		host.BeginOverlay();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrix(0, memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.PrepareDrawState(instance);
		uint flags = memory.ReadUInt32(RenderFlags);
		memory.WriteUInt32(SaveFlags, flags);
		memory.WriteUInt32(SaveWordC, memory.ReadUInt32(RenderWordC));
		memory.WriteUInt32(SaveWordD, memory.ReadUInt32(RenderWordD));
		memory.WriteUInt32(SaveWordE, memory.ReadUInt32(RenderWordE));
		memory.WriteUInt32(SaveWordF, memory.ReadUInt32(RenderWordF));
		memory.WriteUInt32(SaveWordA, memory.ReadUInt32(RenderWordA));
		memory.WriteUInt32(SaveWordB, memory.ReadUInt32(RenderWordB));
		memory.WriteUInt32(RenderFlags, flags | DrawFlagBits);
		host.SetDrawOptionBit();
		host.SetDepthRange(-1, 0x800);
		host.SetColorFromRecord(instance + colorOffset);
		host.DrawBody(instance);
		host.ClearDrawOptionBit();
		memory.WriteUInt32(RenderWordA, memory.ReadUInt32(SaveWordA));
		memory.WriteUInt32(RenderWordB, memory.ReadUInt32(SaveWordB));
		memory.WriteUInt32(RenderWordC, memory.ReadUInt32(SaveWordC));
		memory.WriteUInt32(RenderWordD, memory.ReadUInt32(SaveWordD));
		memory.WriteUInt32(RenderWordE, memory.ReadUInt32(SaveWordE));
		memory.WriteUInt32(RenderWordF, memory.ReadUInt32(SaveWordF));
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SaveFlags));
		host.FinishDraw(instance);
		host.PopMatrix();
		host.EndOverlay();
	}

	/// <summary>The loader of the Estlla and Farlla model instances: allocates 0x14 bytes, constructs the instance from the model of the game state and stores it, or zero, in <paramref name="global"/>.</summary>
	public static uint LoadModel(uint global, bool throughSceneRecord, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		uint instance = host.New(0x14);
		if (instance != 0)
		{
			uint scene = memory.ReadUInt32(memory.ReadUInt32(0x00A9049C) + 0x42C);
			uint model = throughSceneRecord ? memory.ReadUInt32(memory.ReadUInt32(scene + 0x98) + 0x2C) : memory.ReadUInt32(scene + 8);
			host.ConstructModelInstance(instance, model, 0);
		}
		memory.WriteUInt32(global, instance);
		return instance;
	}

	/// <summary>Writes the 1.0, 8.0, 1.5 tuning triplet.</summary>
	public static void WriteTuning(uint address, INativeMemory memory)
	{
		memory.WriteUInt32(address, 0x3F800000);
		memory.WriteUInt32(address + 4, 0x41000000);
		memory.WriteUInt32(address + 8, 0x3FC00000);
	}

	/// <summary>Releases a model instance: deletes it with flags 1 unless the global is zero, and clears the global.</summary>
	public static void ReleaseModel(uint global, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		uint instance = memory.ReadUInt32(global);
		if (instance != 0)
			host.DeleteModelInstance(instance, 1);
		memory.WriteUInt32(global, 0);
	}
}
