using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class BoxContainerTestHost(LowRangeVector machine) : ResultsRecordingHost(machine), IBoxContainerHost
	{
		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyFade(uint fade) => Machine.Call(0x006111BC).Ecx(fade).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void DestroyB25EE0(uint instance) => Machine.Call(0x006185E8).Ecx(instance).Add();
		public void ConstructContainerBase(uint instance, uint parent, uint spawn) => Machine.Call(0x0064DF84).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void ConstructSiblingContainer(uint instance, uint parent, uint spawn) => Machine.Call(0x00652714).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public uint GetLoaderModel(uint archive, int index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(0x005B8610); }
		public uint GetLoaderTextures(uint archive, int index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next(0x005B8624); }
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void BeginOverlay() => Machine.Call(0x0082DBAC).Add();
		public void EndOverlay() => Machine.Call(0x0082DAB0).Add();
		public void CallSlot81(uint instance) => Machine.Call(Machine.ReadUInt32(Machine.ReadUInt32(instance) + 0x144)).Ecx(instance).Add();
		public void ApplyPosition(uint instance, uint position, int flag) => Machine.Call(0x005C9874).Arg(instance).Arg(position).Arg(flag).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void StartHitEffect(uint instance, uint argument) => Machine.Call(0x0064EB14).Ecx(instance).Arg(argument).Add();
		public void MarkLinkedObject(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public void SpawnEffect(uint position, int kind, int scale) =>
			Machine.Call(0x0050B7A4).Arg(position).Arg(kind).Arg(scale).Data(position, 12).Add();

		public void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void PlayBreakSound(uint instance) => Machine.Call(0x0064DE10).Ecx(instance).Add();
	}

	[Fact]
	public void BoxContainerDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00651B60_box_container_destroy.json", 18, m =>
		{
			var host = new BoxContainerTestHost(m);
			switch (m.Entry)
			{
				case 0x00651B60: BoxContainerObjects.DeletingDestroyFirst(m.Ecx, m.Arg(0), m, host); break;
				case 0x00651B84: BoxContainerObjects.DestroyFirst(m.Ecx, m, host); break;
				case 0x00651C0C: BoxContainerObjects.DeletingDestroySecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x00651C30: BoxContainerObjects.DestroySecond(m.Ecx, m, host); break;
				case 0x00651CB8: BoxContainerObjects.DeletingDestroyThird(m.Ecx, m.Arg(0), m, host); break;
				case 0x00651CDC: BoxContainerObjects.DestroyThird(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BoxContainerObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00651D64_box_container.json", 79, m =>
		{
			var host = new BoxContainerTestHost(m);
			switch (m.Entry)
			{
				case 0x00651D64: BoxContainerObjects.ReleaseArchiveTexturesArchive(m, host); break;
				case 0x00651D84: BoxContainerObjects.DrawWithTextureGlobal(m.Ecx, m, host); break;
				case 0x00651E0C: BoxContainerObjects.HandleHitClearingCollider(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00651EA8: BoxContainerObjects.BreakWithTextureGlobal(m.Ecx, m, host); break;
				case 0x00652140: Assert.Equal(m.Eax, BoxContainerObjects.Create(m.Arg(0), m, host)); break;
				case 0x006521BC: Assert.Equal(m.Eax, BoxContainerObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00652278: BoxContainerObjects.ReleaseGlobalTexturesArchive(m, host); break;
				case 0x00652298: BoxContainerObjects.DrawWithArchiveTextures(m.Ecx, m, host); break;
				case 0x00652344: BoxContainerObjects.HandleHitStartingEffect(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x006523C4: BoxContainerObjects.BreakWithArchiveTextures(m.Ecx, m, host); break;
				case 0x00652698: Assert.Equal(m.Eax, BoxContainerObjects.CreateSibling(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
