namespace PsoBB.Game;

/// <summary>
/// Holds the 28-byte attack timing/range template passed to <see cref="CombatActionState.ConfigureWindow"/> (<c>+0x00..+0x1B</c>).
/// </summary>
public sealed class CombatActionTemplate
{
	/// <summary>Base short parameter at <c>+0x00</c>.</summary>
	public short Short0 { get; set; }

	/// <summary>Short parameter at <c>+0x02</c>.</summary>
	public short Short1 { get; set; }

	/// <summary>Short parameter at <c>+0x04</c>.</summary>
	public short Short2 { get; set; }

	/// <summary>Short parameter at <c>+0x06</c>.</summary>
	public short Short3 { get; set; }

	/// <summary>Short parameter at <c>+0x08</c>.</summary>
	public short Short4 { get; set; }

	/// <summary>Short parameter at <c>+0x0A</c>.</summary>
	public short Short5 { get; set; }

	/// <summary>Short parameter at <c>+0x0C</c>.</summary>
	public short Short6 { get; set; }

	/// <summary>Integer base offset at <c>+0x18</c> added to <see cref="Short1"/> and <see cref="Short3"/>.</summary>
	public int BaseOffset { get; set; }
}

/// <summary>
/// Holds the 3-word source reach/angle span descriptor passed as <c>a3</c> to <see cref="CombatActionState.ConfigureWindow"/>.
/// </summary>
public sealed class CombatSourceSpan
{
	/// <summary>Lower bound at <c>+0x00</c>.</summary>
	public short Min { get; set; }

	/// <summary>Upper bound at <c>+0x02</c>.</summary>
	public short Max { get; set; }

	/// <summary>Additive scale operand at <c>+0x04</c> combined with <see cref="CombatActionTemplate.Short5"/>.</summary>
	public short Bonus { get; set; }
}

/// <summary>
/// Configures and stores scaled combat hitbox, timing, and elemental parameter blocks (<c>0x00770DA4</c>).
/// </summary>
public sealed class CombatActionState
{
	private const float AngleScale = 0.1f;

	/// <summary>Flag bit (<c>0x04</c>) that suppresses scaling of <see cref="VerticalValue"/> and zeroes <see cref="InitialVerticalValue"/> (<c>+744</c>).</summary>
	public const uint SuppressVerticalBit = 4u;

	/// <summary>Gets or sets the primary range multiplier applied to <see cref="BaseValue0"/> and <see cref="BaseSpan"/> (<c>+632</c>).</summary>
	public float PrimaryScale { get; set; }

	/// <summary>Gets or sets the secondary multiplier applied to <see cref="BaseStatC"/> (<c>+644</c>).</summary>
	public float SecondaryScale { get; set; }

	/// <summary>Gets or sets the bound attack timing template (<c>+692</c>).</summary>
	public CombatActionTemplate? Template { get; set; }

	/// <summary>Gets or sets the primary output at <c>+700</c>.</summary>
	public short HorizontalValue { get; set; }

	/// <summary>Gets or sets the secondary output at <c>+702</c>.</summary>
	public short VerticalValue { get; set; }

	/// <summary>Gets or sets the horizontal bias added to scaled <see cref="CombatActionTemplate.Short3"/> (<c>+704</c>).</summary>
	public short HorizontalBias { get; set; }

	/// <summary>Gets or sets the vertical bias added to scaled <see cref="CombatActionTemplate.Short1"/> (<c>+706</c>).</summary>
	public short VerticalBias { get; set; }

	/// <summary>Gets or sets unscaled base value <c>Short0</c> (<c>+708</c>).</summary>
	public short BaseValue0 { get; set; }

	/// <summary>Gets or sets unscaled source span delta (<c>+710</c>).</summary>
	public short BaseSpan { get; set; }

	/// <summary>Gets or sets clamped base stat at <c>+712</c>.</summary>
	public short BaseStatA { get; set; }

	/// <summary>Gets or sets clamped base stat at <c>+714</c>.</summary>
	public short BaseStatC { get; set; }

	/// <summary>Gets or sets scaled value at <c>+716</c>.</summary>
	public short ScaledValue0 { get; set; }

	/// <summary>Gets or sets scaled source span delta at <c>+718</c>.</summary>
	public short ScaledSpan { get; set; }

	/// <summary>Gets or sets clamped stat mirror at <c>+720</c>.</summary>
	public short MirroredStatA { get; set; }

	/// <summary>Gets or sets scaled stat at <c>+722</c>.</summary>
	public short ScaledStatC { get; set; }

	/// <summary>Gets or sets scaled angle parameter at <c>+724</c>.</summary>
	public short ScaledAngle { get; set; }

	/// <summary>Gets or sets template <c>Short6</c> copy at <c>+726</c>.</summary>
	public short ActionKind { get; set; }

	/// <summary>Gets or sets state flags bitmask (<c>+744</c>).</summary>
	public uint Flags { get; set; }

	/// <summary>Gets or sets copied target word <c>[1]</c> (<c>+758</c>).</summary>
	public short TargetWord1 { get; set; }

	/// <summary>Gets or sets copied target word <c>[3]</c> (<c>+760</c>).</summary>
	public short TargetWord3 { get; set; }

	/// <summary>Gets or sets copied target word <c>[2]</c> (<c>+762</c>).</summary>
	public short TargetWord2 { get; set; }

	/// <summary>Gets or sets copied target word <c>[5]</c> (<c>+764</c>).</summary>
	public short TargetWord5 { get; set; }

	/// <summary>Gets or sets copied target word <c>[4]</c> (<c>+766</c>).</summary>
	public short TargetWord4 { get; set; }

	/// <summary>Gets or sets the cached source span (<c>+796</c>).</summary>
	public CombatSourceSpan? SourceSpan { get; set; }

	/// <summary>Gets or sets the cached 15-short target stat table (<c>+800</c>).</summary>
	public short[]? TargetStats { get; set; }

	/// <summary>Gets or sets initial horizontal value saved when a new template is bound (<c>+820</c>).</summary>
	public short InitialHorizontalValue { get; set; }

	/// <summary>Gets or sets initial vertical value saved when a new template is bound or cleared by <see cref="SuppressVerticalBit"/> (<c>+822</c>).</summary>
	public short InitialVerticalValue { get; set; }

	/// <summary>
	/// Binds optional template/source/target records and computes scaled timing and range metrics (<c>0x00770DA4</c>).
	/// </summary>
	/// <param name="template">Optional attack template; when <see langword="null"/>, reuses <see cref="Template"/>.</param>
	/// <param name="sourceSpan">Optional source span; when <see langword="null"/>, reuses <see cref="SourceSpan"/>.</param>
	/// <param name="targetStats">Optional 15-short target stats array; when <see langword="null"/>, reuses <see cref="TargetStats"/>.</param>
	/// <param name="scaleX">Horizontal/primary scale factor (<c>a5</c>).</param>
	/// <param name="scaleY">Vertical/secondary scale factor (<c>a6</c>).</param>
	/// <returns><see langword="true"/> if all three records are bound; otherwise <see langword="false"/>.</returns>
	[Original(0x00770DA4)]
	public bool ConfigureWindow(
		CombatActionTemplate? template,
		CombatSourceSpan? sourceSpan,
		short[]? targetStats,
		float scaleX,
		float scaleY)
	{
		bool hasNewTemplate = template is not null;
		if (template is not null)
		{
			Template = template;
		}
		else
		{
			template = Template;
			if (template is null)
				return false;
		}

		short horiz = unchecked((short)(int)((double)scaleX * (template.BaseOffset + template.Short3) + HorizontalBias));
		HorizontalValue = horiz;
		if (hasNewTemplate)
			InitialHorizontalValue = horiz;

		if ((Flags & SuppressVerticalBit) != 0)
		{
			VerticalValue = 0;
			InitialVerticalValue = 0;
		}
		else
		{
			short vert = unchecked((short)(int)((double)scaleY * (template.BaseOffset + template.Short1) + VerticalBias));
			VerticalValue = vert;
			if (hasNewTemplate)
				InitialVerticalValue = vert;
		}

		if (sourceSpan is not null)
		{
			SourceSpan = sourceSpan;
		}
		else
		{
			sourceSpan = SourceSpan;
			if (sourceSpan is null)
				return false;
		}

		if (targetStats is not null)
		{
			TargetStats = targetStats;
		}
		else
		{
			targetStats = TargetStats;
			if (targetStats is null)
				return false;
		}

		BaseValue0 = template.Short0;
		short span = unchecked((short)(sourceSpan.Max - sourceSpan.Min));
		BaseSpan = span;

		short statA = unchecked((short)(targetStats[0] + template.Short2));
		if (statA <= 0)
			statA = 0;
		MirroredStatA = statA;
		BaseStatA = statA;

		int statCInt = unchecked((short)(targetStats[14] + template.Short4));
		if (statCInt <= 0)
			statCInt = 0;
		short statC = unchecked((short)statCInt);
		BaseStatC = statC;

		ScaledAngle = unchecked((short)(int)((double)(template.Short5 + sourceSpan.Bonus) * AngleScale));
		ActionKind = template.Short6;

		TargetWord1 = targetStats[1];
		TargetWord3 = targetStats[3];
		TargetWord2 = targetStats[2];
		TargetWord4 = targetStats[4];
		TargetWord5 = targetStats[5];

		ScaledValue0 = unchecked((short)(template.Short0 + (int)((double)template.Short0 * PrimaryScale)));
		ScaledSpan = unchecked((short)(span + (int)((double)PrimaryScale * span)));
		ScaledStatC = unchecked((short)(statCInt + (int)((double)statCInt * SecondaryScale)));
		return true;
	}
}
