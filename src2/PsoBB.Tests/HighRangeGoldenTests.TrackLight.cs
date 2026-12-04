using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class TrackLightTestHost : RecordingObjectHost, ITrackLightHost
	{
		private readonly Dictionary<uint, uint[]> _results = [];
		private readonly Dictionary<uint, int> _used = [];
		private int _samples;

		public TrackLightTestHost(LowRangeVector machine) : base(machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement rets))
				return;
			foreach (JsonProperty property in rets.EnumerateObject())
				_results[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		private uint Next(uint ident)
		{
			if (!_results.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		public void DestroyLightBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public uint GetTrackRecord(uint trackIndex) { Machine.Call(0x00645B00).Arg(trackIndex).Add(); return Next(0x00645B00); }
		public void SetTrackTime(float time) => Machine.Call(0x008304C8).Arg(time).Add();
		public uint GetTrackObject(uint trackIndex) { Machine.Call(0x00645AE8).Arg(trackIndex).Add(); return Next(0x00645AE8); }

		public void SampleTrackObject(uint animation, Span<float> position)
		{
			Machine.Call(0x0082FACC).Ecx(animation).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();
			JsonElement rows = Machine.Vector.GetProperty("positions");
			JsonElement row = rows[Math.Min(_samples++, rows.GetArrayLength() - 1)];
			for (int k = 0; k < 3; k++)
				position[k] = BitConverter.UInt32BitsToSingle(row[k].GetUInt32());
		}

		public void AddVector(uint target, ReadOnlySpan<float> addend)
		{
			Machine.Call(0x0082EBAC).Ecx(target).Data(addend).Add();
			JsonElement added = Machine.Vector.GetProperty("added")[0];
			for (int k = 0; k < 3; k++)
				Machine.WriteUInt32(target + 4 * (uint)k, added[k].GetUInt32());
		}

		public int AngleDifference(int from, int to)
		{
			Machine.Call(0x007A900C).Arg(from).Arg(to).Add();
			return unchecked((int)Next(0x007A900C));
		}

		public uint PlaySound(uint sound, uint source, uint position, uint third, uint fourth)
		{
			Machine.Call(0x008144B0).Arg(sound).Arg(source).Arg(position).Arg(third).Arg(fourth).Data(position, 12).Add();
			return Next(0x008144B0);
		}

		public void SetSoundParameter(uint handle, int parameter, int value) => Machine.Call(0x00814664).Arg(handle).Arg(parameter).Arg(value).Add();

		public uint CreateLight(uint position, uint kind, uint size)
		{
			Machine.Call(0x0050981C).Arg(position).Arg(kind).Arg(size).Add();
			return Next(0x0050981C);
		}

		public float Sine(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082DCBC));
		}

		public float Cosine(int angle)
		{
			Machine.Call(0x0082DDD8).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082DDD8));
		}

		public void SetLightPosition(uint light, ReadOnlySpan<float> position) => Machine.Call(0x00508DB8).Ecx(light).Arg(LowRangeCall.Stack).Data(position).Add();
	}

	[Fact]
	public void TrackLightRunsItsDestructorsAndUpdates()
	{
		LowRangeVector.Replay("00644E4C_track_light.json", 65, m =>
		{
			var host = new TrackLightTestHost(m);
			switch (m.Entry)
			{
				case 0x00644E4C: TrackLightObjects.DeletingDestroy(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00644EE4: TrackLightObjects.DeletingDestroyBase(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00644E70: TrackLightObjects.Destroy(m.Ecx, m, host); break;
				case 0x00644F08: TrackLightObjects.DestroyBase(m.Ecx, m, host); break;
				case 0x006450D4:
				{
					float[] position = new float[3];
					bool inside = TrackLightObjects.SampleTrack(m.Vector.GetProperty("track").GetInt32(),
						BitConverter.UInt32BitsToSingle(m.Vector.GetProperty("time").GetUInt32()), position, m, host);
					for (int k = 0; k < 3; k++)
						m.WriteUInt32(m.Edx + 4 * (uint)k, BitConverter.SingleToUInt32Bits(position[k]));
					Assert.Equal(inside ? 1u : 0u, m.Eax);
					break;
				}
				case 0x00644F58: Assert.Equal(TrackLightObjects.UpdateTrackPosition(m.Ecx, m, host) ? 1u : 0u, m.Eax); break;
				case 0x00645164: TrackLightObjects.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}
}
