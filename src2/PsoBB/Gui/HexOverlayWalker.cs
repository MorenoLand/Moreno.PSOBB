namespace PsoBB.Gui;

/// <summary>
/// Represents one 2D grid coordinate inside <see cref="HexOverlayWalker.Trail"/> (<c>4</c> bytes).
/// </summary>
public struct HexGridCoord
{
	/// <summary>Horizontal column index (<c>0..21</c>).</summary>
	public short X;

	/// <summary>Vertical row index (<c>0..19</c>).</summary>
	public short Y;
}

/// <summary>
/// Drives the animated 32-point staggered hex-grid trail walker overlay (<c>0x0067B9EC</c>).
/// </summary>
public sealed class HexOverlayWalker
{
	/// <summary>Inclusive horizontal grid limit (<c>0..21</c>).</summary>
	public const int MaxColumn = 21;

	/// <summary>Exclusive vertical grid limit (<c>0..19</c>).</summary>
	public const int RowCount = 20;

	/// <summary>Number of trail history samples stored in <see cref="Trail"/>.</summary>
	public const int TrailLength = 32;

	private const float StepInterval = 1.0f;
	private const float RandomDivisor = 32768.0f;
	private const float RandomBucketScale = 2.99f;

	/// <summary>
	/// Shipped 6-group staggered grid neighbor delta table at <c>0x009CA580</c> (<c>(dx, dy)</c> pairs per parity).
	/// </summary>
	internal static readonly short[] NeighborOffsets =
	[
		-1, 0, 0, -1, 0, 1,
		0, 0, 0, 0, 0, 0,
		1, 0, -1, -1, -1, 1,
		1, 0, 0, -1, 0, 1,
		-1, 0, 1, -1, 1, 1,
		0, 0, 0, 0, 0, 0,
		148, 169, 144, 169,
	];

	/// <summary>Gets the 32-point grid coordinate trail (<c>+0x1C..+0x9B</c>), newest at index <c>0</c>.</summary>
	public HexGridCoord[] Trail { get; } = new HexGridCoord[TrailLength];

	/// <summary>Gets or sets the step timer accumulator (<c>+0x9C</c>).</summary>
	public float StepAccumulator { get; set; }

	/// <summary>
	/// Advances <see cref="StepAccumulator"/> by <paramref name="deltaTime"/> and shifts <see cref="Trail"/>
	/// by one staggered grid step when the interval threshold is reached (<c>0x0067B9EC</c>).
	/// </summary>
	/// <param name="deltaTime">Frame delta time read from <c>0x00A90050</c>.</param>
	/// <param name="randomProvider">Optional RNG returning <c>0..32767</c>; defaults to <see cref="Random.Shared"/>.</param>
	[Original(0x0067B9EC)]
	public void Step(float deltaTime, Func<int>? randomProvider = null)
	{
		double next = (double)deltaTime + StepAccumulator;
		if (next < StepInterval)
		{
			StepAccumulator = (float)next;
			return;
		}

		short curX = Trail[0].X;
		short curY = Trail[0].Y;
		short prevX = Trail[1].X;
		short prevY = Trail[1].Y;
		short backtrackDx = unchecked((short)(prevX - curX));
		short backtrackDy = unchecked((short)(prevY - curY));
		StepAccumulator = 0.0f;

		for (int i = TrailLength - 1; i > 0; i--)
			Trail[i] = Trail[i - 1];

		int parityGroup = 3 * (curY & 1) + curX % 3;
		int blockedCount = 0;
		int lastOpen = -1;

		bool oob0, oob1, oob2;
		bool back0, back1, back2;

		int tableBase = parityGroup * 6;
		short dx0 = NeighborOffsets[tableBase];
		short dy0 = NeighborOffsets[tableBase + 1];
		back0 = dx0 == backtrackDx && dy0 == backtrackDy;
		if (unchecked((uint)(short)(curX + dx0)) > MaxColumn || unchecked((uint)(short)(curY + dy0)) >= RowCount)
		{
			oob0 = true;
			blockedCount++;
		}
		else
		{
			oob0 = false;
			lastOpen = 0;
		}

		short dx1 = NeighborOffsets[tableBase + 2];
		short dy1 = NeighborOffsets[tableBase + 3];
		back1 = dx1 == backtrackDx && dy1 == backtrackDy;
		if (unchecked((uint)(short)(curX + dx1)) > MaxColumn || unchecked((uint)(short)(curY + dy1)) >= RowCount)
		{
			oob1 = true;
			blockedCount++;
		}
		else
		{
			oob1 = false;
			lastOpen = 1;
		}

		short dx2 = NeighborOffsets[tableBase + 4];
		short dy2 = NeighborOffsets[tableBase + 5];
		back2 = dx2 == backtrackDx && dy2 == backtrackDy;
		if (unchecked((uint)(short)(curX + dx2)) > MaxColumn || unchecked((uint)(short)(curY + dy2)) >= RowCount)
		{
			oob2 = true;
			blockedCount++;
		}
		else
		{
			oob2 = false;
			lastOpen = 2;
		}

		int choice;
		if (blockedCount == 2)
		{
			choice = lastOpen;
		}
		else if (blockedCount == 1)
		{
			if (!oob0 && !back0)
				choice = 0;
			else if (!oob1 && !back1)
				choice = 1;
			else if (!oob2 && !back2)
				choice = 2;
			else
				choice = 3;
		}
		else if (blockedCount != 0)
		{
			choice = 0;
		}
		else
		{
			int rawRand = randomProvider is not null ? randomProvider() : Random.Shared.Next(0x8000);
			choice = (int)((double)rawRand / RandomDivisor * RandomBucketScale);
			if (IsBlockedOrBacktrack(choice, oob0, oob1, oob2, back0, back1, back2))
			{
				choice = choice + 1 >= 3 ? 0 : choice + 1;
				if (IsBlockedOrBacktrack(choice, oob0, oob1, oob2, back0, back1, back2))
				{
					choice = choice + 1 >= 3 ? 0 : choice + 1;
					if (IsBlockedOrBacktrack(choice, oob0, oob1, oob2, back0, back1, back2))
						choice = choice + 1 >= 3 ? 0 : choice + 1;
				}
			}
		}

		int stepIdx = tableBase + choice * 2;
		Trail[0] = new HexGridCoord
		{
			X = unchecked((short)(NeighborOffsets[stepIdx] + curX)),
			Y = unchecked((short)(NeighborOffsets[stepIdx + 1] + curY)),
		};
	}

	private static bool IsBlockedOrBacktrack(int idx, bool oob0, bool oob1, bool oob2, bool back0, bool back1, bool back2) => idx switch
	{
		0 => oob0 || back0,
		1 => oob1 || back1,
		_ => oob2 || back2,
	};
}
