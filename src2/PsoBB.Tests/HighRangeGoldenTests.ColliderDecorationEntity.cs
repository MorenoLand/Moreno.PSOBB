using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ColliderDecorationEntityTestHost : RecordingObjectHost, IColliderDecorationEntityHost
	{
		private readonly ReplayedValues _values;

		public ColliderDecorationEntityTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Next(0x005CABA4);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public void ConstructEntityBase(uint instance, uint taskList) => Machine.Call(0x007B4B48).Ecx(instance).Arg(taskList).Add();

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();

		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void DrawWholeModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		public void ReleaseTextures(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();

		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
	}

	[Fact]
	public void ColliderDecorationEntity_MatchUnicornGolden() =>
		LowRangeVector.Replay("00667714_collider_decoration_entity.json", 22, m =>
		{
			var host = new ColliderDecorationEntityTestHost(m);
			switch (m.Entry)
			{
				case 0x00667714: ColliderDecorationEntityObject.InitializeTuningGlobals(m); break;
				case 0x00667734: ColliderDecorationEntityObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00667758: ColliderDecorationEntityObject.Destroy(m.Ecx, m, host); break;
				case 0x006677C0: ColliderDecorationEntityObject.Draw(m.Ecx, m, host); break;
				case 0x0066781C: ColliderDecorationEntityObject.ReleaseResources(m, host); break;
				case 0x00667860: Assert.Equal(m.Eax, ColliderDecorationEntityObject.Create(m.Arg(0), m, host)); break;
				case 0x006678DC: Assert.Equal(m.Eax, ColliderDecorationEntityObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
