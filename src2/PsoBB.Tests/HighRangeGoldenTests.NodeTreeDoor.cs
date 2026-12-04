using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class NodeTreeDoorHost(LowRangeVector machine) : RecordingObjectHost(machine), INodeTreeDoorHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint address) => _values.Next($"call_{address:X8}");

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyDoorBase(uint instance) => Machine.Call(0x00619B10).Ecx(instance).Add();
		public void ConstructDoorBase(uint instance, uint parent) => Machine.Call(0x00619DF0).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void InitializeColliderTemplate(uint instance, uint template, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveTextureList(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void ShowDebugValue(uint id, uint text, uint value) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(value).Add();
		public void SetNodeState(uint record, uint state) => Machine.Call(0x0081A588).Arg(record).Arg(state).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateNode(uint rotation, uint flag) => Machine.Call(0x00830DF8).Ecx(rotation).Edx(flag).Add();
		public void ScaleNode(uint vector) => Machine.Call(0x00831290).Ecx(vector).Add();
		public void DrawModelNode(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void EnableRenderState() => Machine.Call(0x0082DAB0).Add();
		public void SetRenderColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();

		public uint IsOccupantWithinRange(uint instance, uint range)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(range).Add();
			return Next(0x006134C8);
		}

		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();

		public uint GetAreaMode()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public void PlaySound(int sound, uint position, uint first, uint second) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Add();
	}

	[Fact]
	public void NodeTreeDoorLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("00653038_node_tree_door_lifecycle.json", 20, m =>
		{
			var host = new NodeTreeDoorHost(m);
			switch (m.Entry)
			{
				case 0x00653038: NodeTreeDoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065305C: NodeTreeDoorObject.Destroy(m.Ecx, m, host); break;
				case 0x00653308: NodeTreeDoorObject.ShowDebugReadout(m.Ecx, m, host); break;
				case 0x0065332C: NodeTreeDoorObject.ReleaseArchive(m, host); break;
				case 0x006533C8: Assert.Equal(m.Eax, NodeTreeDoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065334C: Assert.Equal(m.Eax, NodeTreeDoorObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void NodeTreeDoorDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("006530C4_node_tree_door_draw.json", 61, m =>
		{
			var host = new NodeTreeDoorHost(m);
			switch (m.Entry)
			{
				case 0x006530C4: NodeTreeDoorObject.Draw(m.Ecx, m, host); break;
				case 0x006530DC: NodeTreeDoorObject.DrawIdle(m.Ecx, m, host); break;
				case 0x00653164: NodeTreeDoorObject.DrawNodeTree(m.Ecx, m.Arg(0), m, host); break;
				case 0x00653240: NodeTreeDoorObject.DrawActive(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void NodeTreeDoorStep_MatchUnicornGolden() =>
		LowRangeVector.Replay("006534CC_node_tree_door_step.json", 99, m =>
		{
			var host = new NodeTreeDoorHost(m);
			switch (m.Entry)
			{
				case 0x006534CC: NodeTreeDoorObject.Step(m.Ecx, m, host); break;
				case 0x006535BC: NodeTreeDoorObject.StepRise(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
