using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private static readonly float[] RockCaveTransformedVector = [1.25f, 0.5f, -2.5f];

	private sealed class RockCaveHost : RecordingObjectHost, IRockCaveHost
	{
		private readonly ReplayedValues _values;

		public RockCaveHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("allocation");
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("archives");
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)_values.Next("area");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void ConstructFieldBase(uint instance) => Machine.Call(0x006338E8).Ecx(instance).Add();
		public void ConstructFieldBaseVariant(uint instance) => Machine.Call(0x00633B80).Ecx(instance).Add();
		public void DestroyLinkBase(uint instance) => Machine.Call(0x0063323C).Ecx(instance).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00632B0C).Ecx(instance).Add();

		public void ApplySpawnRecord(uint instance, uint function, uint record)
		{
			if (function != 0x007BA33C)
				throw new InvalidOperationException($"Unexpected spawn function 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(record).Add();
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyEffectHolder(uint member) => Machine.Call(0x005770EC).Ecx(member).Add();

		public uint ConstructChildHolder(uint instance, uint argument)
		{
			Machine.Call(0x00635484).Ecx(instance).Arg(argument).Add();
			return instance;
		}

		public uint CreateEffect(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x0065F960).Arg(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("effect");
		}

		public void TransformVector(uint matrix, Span<float> vector)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data<float>(vector).Add();
			RockCaveTransformedVector.CopyTo(vector);
		}

		public void AddVector(Span<float> vector, ReadOnlySpan<float> other) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Data<float>(vector).Data(other).Add();

		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void ConstructEffectObject(uint instance, uint parent, ReadOnlySpan<byte> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void ReleaseTextures(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextures(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
	}

	[Fact]
	public void RockCave_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00634208_rock_cave.json", 123, m =>
		{
			var host = new RockCaveHost(m);
			switch (m.Entry)
			{
				case 0x00634208: Assert.Equal(m.Eax, RockCaveObjects.ConstructPlainRock0(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00634338: Assert.Equal(m.Eax, RockCaveObjects.ConstructPlainRock1(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00634468: Assert.Equal(m.Eax, RockCaveObjects.ConstructPlainRock2(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00634598: Assert.Equal(m.Eax, RockCaveObjects.ConstructPlainRock3(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006342C0: Assert.Equal(m.Eax, RockCaveObjects.CreatePlainRock1(m.Arg(0), m, host)); break;
				case 0x006343F0: Assert.Equal(m.Eax, RockCaveObjects.CreatePlainRock2(m.Arg(0), m, host)); break;
				case 0x00634520: Assert.Equal(m.Eax, RockCaveObjects.CreatePlainRock3(m.Arg(0), m, host)); break;
				case 0x006347A4: Assert.Equal(m.Eax, RockCaveObjects.ConstructLinkBase(m.Ecx, m, host)); break;
				case 0x006346C8: Assert.Equal(m.Eax, RockCaveObjects.ConstructLinkRock0(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00634850: Assert.Equal(m.Eax, RockCaveObjects.ConstructLinkRock1(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006349A4: Assert.Equal(m.Eax, RockCaveObjects.ConstructLinkRock2(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00634650: Assert.Equal(m.Eax, RockCaveObjects.CreateLinkRock0(m.Arg(0), m, host)); break;
				case 0x006347D8: Assert.Equal(m.Eax, RockCaveObjects.CreateLinkRock1(m.Arg(0), m, host)); break;
				case 0x0063492C: Assert.Equal(m.Eax, RockCaveObjects.CreateLinkRock2(m.Arg(0), m, host)); break;
				case 0x006350B8: Assert.Equal(m.Eax, RockCaveObjects.ConstructEffectRock(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00635040: Assert.Equal(m.Eax, RockCaveObjects.CreateEffectRock(m.Arg(0), m, host)); break;
				case 0x0063540C: Assert.Equal(m.Eax, RockCaveObjects.CreateChildHolderRock(m.Arg(0), host)); break;
				case 0x00635260: RockCaveObjects.SpawnEffect(m.Ecx, m, host); break;
				case 0x00634DC4: RockCaveObjects.DeletingDestroyEffectRock(m.Ecx, m.Arg(0), m, host); break;
				case 0x00634DE8: RockCaveObjects.DestroyEffectRock(m.Ecx, m, host); break;
				case 0x00634E74: RockCaveObjects.DeletingDestroyChildHolderRock(m.Ecx, m.Arg(0), m, host); break;
				case 0x00634E98: RockCaveObjects.DestroyChildHolderRock(m.Ecx, m, host); break;
				case 0x00634F38: RockCaveObjects.DeletingDestroyLastRock(m.Ecx, m.Arg(0), m, host); break;
				case 0x00634F5C: RockCaveObjects.DestroyLastRock(m.Ecx, m, host); break;
				case 0x00634A80: RockCaveObjects.ResetCaveFloats(m); break;
				case 0x00634AA0: RockCaveObjects.LoadArchives(m, host); break;
				case 0x00634FFC: RockCaveObjects.ReleaseSharedArchive(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
