using PsoBB.Core;

namespace PsoBB.Save;

/// <summary>The native services the save-check prompt at 0x00407AE0..0x00407F3C calls.</summary>
public interface ISaveCheckPromptHost : INativeObjectHost
{
	/// <summary>0x61CDB0: an empty function (called with no argument pushed).</summary>
	void EmptyHook();

	/// <summary>0x415700: releases the texture list held at <c>0xA3B1D4</c> and clears the global.</summary>
	void ReleaseTexturesA3B1D4();

	/// <summary>0x415138: releases the texture list held at <c>0xA3B1CC</c> and clears the global.</summary>
	void ReleaseTexturesA3B1CC();

	/// <summary>0x694C6C: returns the active controller index.</summary>
	uint ActiveController();

	/// <summary>0x7C1160: whether the controller state at <paramref name="pad"/> pressed <paramref name="mask"/> (thiscall, ret 4).</summary>
	int IsPadPressed(uint pad, uint mask);

	/// <summary>0x7A630C: stores four dwords at +0x18..+0x24 of the scene manager (thiscall, ret 0x10).</summary>
	void StoreSceneRequest(uint manager, int first, int second, int third, int fourth);

	/// <summary>0x70873C: sets bit 1 of the dword at <c>0xA978AC</c>.</summary>
	void SetFlagA978AC();
}

/// <summary>
/// The save-check prompt (vtable <c>0xAF2438</c>, 0x34 bytes, single instance at <c>0xA3AD08</c>): after 150 frames it
/// waits for confirm or cancel on the active pad (+0x30) and stores the choice for its kind (+0x24) at <c>0xA3AD04</c>.
/// </summary>
public static class SaveCheckPrompt
{
	/// <summary>The prompt's vtable.</summary>
	public const uint Vtable = 0x00AF2438;

	/// <summary>The global holding the single prompt.</summary>
	public const uint Instance = 0x00A3AD08;

	/// <summary>The global receiving the prompt's choice.</summary>
	public const uint Choice = 0x00A3AD04;

	/// <summary>The dword the prompt copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3020;

	/// <summary>The global holding the parent the prompt is created under.</summary>
	public const uint ParentGlobal = 0x00ACA338;

	/// <summary>The controller states, 0x50 bytes per pad.</summary>
	public const uint PadStates = 0x00AAE75C;

	/// <summary>The confirm button mask.</summary>
	public const uint ConfirmMask = 0x00A0F674;

	/// <summary>The cancel button mask.</summary>
	public const uint CancelMask = 0x00A0F678;

	/// <summary>The dismiss button mask, accepted with confirm.</summary>
	public const uint DismissMask = 0x00A0F698;

	/// <summary>The scene manager the prompt stores scene requests in.</summary>
	public const uint SceneManager = 0x00AAB384;

	private const uint State = 0x1C;
	private const uint Kind = 0x24;
	private const uint Counter = 0x28;
	private const uint Pad = 0x30;

	/// <summary>The deleting destructor (thiscall flags, ret 4).</summary>
	[Original(0x00407AE0)]
	public static void Delete(uint instance, int flags, INativeMemory memory, ISaveCheckPromptHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The destructor: clears the instance global, then runs the base destructor.</summary>
	[Original(0x00407B04)]
	public static void Destroy(uint instance, INativeMemory memory, ISaveCheckPromptHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Instance, 0);
		host.DestroyBase(instance);
	}

	/// <summary>Releases the two texture lists and clears the instance global.</summary>
	[Original(0x00407B5C)]
	public static void ReleaseTextures(INativeMemory memory, ISaveCheckPromptHost host)
	{
		host.ReleaseTexturesA3B1D4();
		host.ReleaseTexturesA3B1CC();
		memory.WriteUInt32(Instance, 0);
	}

	/// <summary>Returns the existing prompt, or creates one (0x34 bytes) under <c>[0xACA338]</c>; zero when the allocation fails.</summary>
	[Original(0x00407B74)]
	public static uint Create(INativeMemory memory, ISaveCheckPromptHost host)
	{
		uint existing = memory.ReadUInt32(Instance);
		if (existing != 0)
			return existing;
		uint instance = host.Allocate(0x34);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(ParentGlobal), memory, host);
	}

	/// <summary>
	/// The constructor (thiscall parent, ret 4): holds the prompt, clears +0x1C/+0x20/+0x28/+0x2C and stores the active
	/// controller at +0x30; the kind (+0x24) is left as it is.
	/// </summary>
	[Original(0x00407BF0)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, ISaveCheckPromptHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Instance, instance);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + State, 0);
		memory.WriteUInt32(instance + 0x20, 0);
		memory.WriteUInt32(instance + Counter, 0);
		memory.WriteUInt32(instance + 0x2C, 0);
		memory.WriteUInt32(instance + Pad, host.ActiveController());
		return instance;
	}

	/// <summary>
	/// The step: state 0 goes to 1, state 2 goes to 3 after frame 150, state 3 decides on the kind's buttons, state 4
	/// marks the task for release (word +8 bit 0); the frame counter (+0x28) counts every step.
	/// </summary>
	[Original(0x00407C6C)]
	public static void Step(uint instance, INativeMemory memory, ISaveCheckPromptHost host)
	{
		switch (memory.ReadUInt32(instance + State))
		{
			case 0:
				memory.WriteUInt32(instance + State, 1);
				break;
			case 2:
				if ((int)memory.ReadUInt32(instance + Counter) > 150)
					memory.WriteUInt32(instance + State, 3);
				break;
			case 3:
				Decide(instance, memory, host);
				break;
			case 4:
				memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
				break;
		}
		memory.WriteUInt32(instance + Counter, memory.ReadUInt32(instance + Counter) + 1);
	}

	/// <summary>Returns 1 when the active pad pressed confirm or dismiss, else 0.</summary>
	[Original(0x00407F08)]
	public static int IsConfirmPressed(uint instance, INativeMemory memory, ISaveCheckPromptHost host)
	{
		uint mask = memory.ReadUInt32(ConfirmMask) | memory.ReadUInt32(DismissMask);
		return host.IsPadPressed(PadOf(instance, memory), mask) != 0 ? 1 : 0;
	}

	/// <summary>Returns 1 when the active pad pressed cancel, else 0.</summary>
	[Original(0x00407F3C)]
	public static int IsCancelPressed(uint instance, INativeMemory memory, ISaveCheckPromptHost host) =>
		host.IsPadPressed(PadOf(instance, memory), memory.ReadUInt32(CancelMask)) != 0 ? 1 : 0;

	private static uint PadOf(uint instance, INativeMemory memory) => PadStates + 0x50 * memory.ReadUInt32(instance + Pad);

	/// <summary>State 3: picks the choice for the kind (+0x24, 0..12 through the table at <c>0x8F8E70</c>, others as kind 1).</summary>
	private static void Decide(uint instance, INativeMemory memory, ISaveCheckPromptHost host)
	{
		switch (memory.ReadUInt32(instance + Kind))
		{
			case 0:
				memory.WriteUInt32(instance + State, 4);
				break;
			case 4:
				if (IsConfirmPressed(instance, memory, host) != 0)
					Finish(instance, 2, memory);
				break;
			case 5:
				if (IsConfirmPressed(instance, memory, host) != 0)
					Finish(instance, 1, memory);
				else if (IsCancelPressed(instance, memory, host) != 0)
					Finish(instance, 2, memory);
				break;
			case 6:
				if (IsConfirmPressed(instance, memory, host) != 0)
				{
					host.EmptyHook();
					Finish(instance, 3, memory);
					host.StoreSceneRequest(SceneManager, 0, 0, 0, 0);
				}
				else if (IsCancelPressed(instance, memory, host) != 0)
					Finish(instance, 2, memory);
				break;
			case 7:
				if (IsConfirmPressed(instance, memory, host) != 0)
				{
					Finish(instance, 3, memory);
					host.StoreSceneRequest(SceneManager, 2, 0, 0, 0);
				}
				else if (IsCancelPressed(instance, memory, host) != 0)
					Finish(instance, 0, memory);
				break;
			case 8:
			case 10:
				if (IsConfirmPressed(instance, memory, host) != 0)
				{
					Finish(instance, 3, memory);
					host.StoreSceneRequest(SceneManager, 8, 0, 0, 0);
					host.SetFlagA978AC();
				}
				break;
			case 9:
			case 11:
			case 12:
				if (IsConfirmPressed(instance, memory, host) != 0)
					Finish(instance, 2, memory);
				break;
			default:
				if (IsConfirmPressed(instance, memory, host) != 0)
				{
					Finish(instance, 3, memory);
					host.StoreSceneRequest(SceneManager, 6, 0, 0, 0);
				}
				else if (IsCancelPressed(instance, memory, host) != 0)
					Finish(instance, 2, memory);
				break;
		}
	}

	private static void Finish(uint instance, uint choice, INativeMemory memory)
	{
		memory.WriteUInt32(Choice, choice);
		memory.WriteUInt32(instance + State, 4);
	}
}
