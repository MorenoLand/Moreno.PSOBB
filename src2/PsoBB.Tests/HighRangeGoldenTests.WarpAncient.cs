using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class WarpAncientHost(LowRangeVector machine) : RecordingObjectHost(machine), IWarpAncientHost
	{
		private static readonly uint[] TransformedVector = [0x3F800000, 0xBF000000, 0x40400000];
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocations");
		}

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureList(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return _values.Next("textures");
		}

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void ConstructBurst(uint instance, uint spawn) => Machine.Call(0x006420A0).Ecx(instance).Arg(spawn).Add();
		public void ReleaseWindow(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public uint LookupText(uint id)
		{
			Machine.Call(0x0073EC50).Arg(id).Add();
			return _values.Next("texts");
		}

		public uint CreateWindow(uint text, uint layout, uint value)
		{
			Machine.Call(0x00714B7C).Arg(text).Arg(layout).Arg(value).Add();
			return _values.Next("windows");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("players");
		}

		public uint GetPlayerName(uint player)
		{
			Machine.Call(0x006936B4).Ecx(player).Add();
			return _values.Next("names");
		}

		public void CopyWideString(uint destination, uint source, int count) => Machine.Call(0x00857DEC).Arg(destination).Arg(source).Arg(count).Add();
		public void SetWindowName(uint window, uint buffer, int slot) => Machine.Call(0x00714D34).Ecx(window).Arg(buffer).Arg(slot).Add();
		public void FillMemory(uint destination, int value, int size) => Machine.Call(0x0086B688).Arg(destination).Arg(value).Arg(size).Add();

		public uint CountPartySlots()
		{
			Machine.Call(0x00691F70).Add();
			return _values.Next("counts");
		}

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public void FlagEntityRecord(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("switch");
		}

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();
		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformVector(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source).Add();
			TransformedVector.CopyTo(destination);
		}

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void AddVector(Span<uint> vector, ReadOnlySpan<uint> other) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Arg("edx=" + LowRangeCall.Stack).Data<uint>(vector).Data(other).Add();

		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters) =>
			Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(parameters).Add();
	}

	[Fact]
	public void WarpAncientModel_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00640EF8_warp_ancient_model.json", 14, m =>
		{
			var host = new WarpAncientHost(m);
			switch (m.Entry)
			{
				case 0x00640EF8: WarpAncientModel.InitializeFirstConstants(m); break;
				case 0x00641050: WarpAncientModel.InitializeSecondConstants(m); break;
				case 0x00640F18: Assert.Equal(m.Eax, WarpAncientModel.Load(m, host)); break;
				case 0x00641538: WarpAncientModel.ReleaseArchives(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WarpAncientNameList_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00640FB4_warp_ancient_name_list.json", 56, m =>
		{
			var host = new WarpAncientHost(m);
			switch (m.Entry)
			{
				case 0x00640FB4:
					Assert.Equal(m.Eax, WarpAncientNameList.Construct(m.Ecx, m.Arg(0), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, host));
					break;
				case 0x00641014: WarpAncientNameList.Release(m.Ecx, m, host); break;
				case 0x00641070: WarpAncientNameList.BuildWindow(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WarpAncientDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00641180_warp_ancient_destructors.json", 56, m =>
		{
			var host = new WarpAncientHost(m);
			switch (m.Entry)
			{
				case 0x00641180: WarpAncientObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00641218: WarpAncientObject.Destroy(m.Ecx, m, host); break;
				case 0x006411A4: WarpAncientObject.DeletingDestroyB2ED98(m.Ecx, m.Arg(0), m, host); break;
				case 0x006411C8: WarpAncientObject.DestroyB2ED98(m.Ecx, m, host); break;
				case 0x00641280: WarpAncientObject.DeletingDestroyB2EDC8(m.Ecx, m.Arg(0), m, host); break;
				case 0x006412A4: WarpAncientObject.DestroyB2EDC8(m.Ecx, m, host); break;
				case 0x006412F4: WarpAncientObject.DeletingDestroyB2EDF8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00641318: WarpAncientObject.DestroyB2EDF8(m.Ecx, m, host); break;
				case 0x00641368: WarpAncientObject.DeletingDestroyB2EE28(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064138C: WarpAncientObject.DestroyB2EE28(m.Ecx, m, host); break;
				case 0x006413DC: WarpAncientObject.DeletingDestroyB2EE58(m.Ecx, m.Arg(0), m, host); break;
				case 0x00641400: WarpAncientObject.DestroyB2EE58(m.Ecx, m, host); break;
				case 0x00641450: WarpAncientObject.DeletingDestroyB2EE88(m.Ecx, m.Arg(0), m, host); break;
				case 0x006414E8: WarpAncientObject.DestroyB2EE88(m.Ecx, m, host); break;
				case 0x00641474: WarpAncientObject.DeletingDestroyB2EEB8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00641498: WarpAncientObject.DestroyB2EEB8(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WarpAncientParts_MatchUnicornGolden() =>
		LowRangeVector.Replay("00641574_warp_ancient_parts.json", 31, m =>
		{
			var host = new WarpAncientHost(m);
			switch (m.Entry)
			{
				case 0x00641C18: Assert.Equal(m.Eax, WarpAncientObject.Construct(m.Ecx, m.IntArg(0), m, host)); break;
				case 0x006415EC: Assert.Equal(m.Eax, WarpAncientObject.ConstructB2ED98(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00641740: Assert.Equal(m.Eax, WarpAncientObject.ConstructB2EDC8(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00641894: Assert.Equal(m.Eax, WarpAncientObject.ConstructB2EDF8(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006419E8: Assert.Equal(m.Eax, WarpAncientObject.ConstructB2EE28(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00641B3C: Assert.Equal(m.Eax, WarpAncientObject.ConstructB2EE58(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00641574: Assert.Equal(m.Eax, WarpAncientObject.CreateB2ED98(m.Arg(0), m, host)); break;
				case 0x006416C8: Assert.Equal(m.Eax, WarpAncientObject.CreateB2EDC8(m.Arg(0), m, host)); break;
				case 0x0064181C: Assert.Equal(m.Eax, WarpAncientObject.CreateB2EDF8(m.Arg(0), m, host)); break;
				case 0x00641970: Assert.Equal(m.Eax, WarpAncientObject.CreateB2EE28(m.Arg(0), m, host)); break;
				case 0x00641AC4: Assert.Equal(m.Eax, WarpAncientObject.CreateB2EE58(m.Arg(0), m, host)); break;
				case 0x00642028: Assert.Equal(m.Eax, WarpAncientObject.CreateBurst(m.Arg(0), host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WarpAncientBurst_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00641CC0_warp_ancient_burst.json", 59, m =>
		{
			var host = new WarpAncientHost(m);
			switch (m.Entry)
			{
				case 0x00641CC0: WarpAncientObject.Step(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
