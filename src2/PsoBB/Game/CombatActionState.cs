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

	/// <summary>Gets or sets the status/effect flag word (<c>+48</c>).</summary>
	public int Flags48 { get; set; }

	/// <summary>Gets or sets timed effect slot A kind (<c>+604</c>).</summary>
	public int EffectKindA { get; set; }

	/// <summary>Gets or sets timed effect slot A scalar (<c>+608</c>).</summary>
	public float EffectValueA { get; set; }

	/// <summary>Gets or sets timed effect slot A timer (<c>+612</c>).</summary>
	public int EffectTimerA { get; set; }

	/// <summary>Gets or sets timed effect slot B kind (<c>+616</c>).</summary>
	public int EffectKindB { get; set; }

	/// <summary>Gets or sets timed effect slot B scalar (<c>+620</c>).</summary>
	public float EffectValueB { get; set; }

	/// <summary>Gets or sets timed effect slot B timer (<c>+624</c>).</summary>
	public int EffectTimerB { get; set; }

	/// <summary>Gets or sets timed effect slot C kind (<c>+628</c>).</summary>
	public int EffectKindC { get; set; }

	/// <summary>Gets or sets timed effect slot C timer (<c>+636</c>).</summary>
	public int EffectTimerC { get; set; }

	/// <summary>Gets or sets timed effect slot D kind (<c>+640</c>).</summary>
	public int EffectKindD { get; set; }

	/// <summary>Gets or sets timed effect slot D timer (<c>+648</c>).</summary>
	public int EffectTimerD { get; set; }

	/// <summary>Gets or sets auxiliary integer state cleared at end of <see cref="ClearEffectsByStage"/> (<c>+652</c>).</summary>
	public int Auxiliary652 { get; set; }

	/// <summary>Gets or sets auxiliary scalar state cleared at end of <see cref="ClearEffectsByStage"/> (<c>+656</c>).</summary>
	public float Auxiliary656 { get; set; }

	/// <summary>Gets or sets auxiliary integer state cleared at end of <see cref="ClearEffectsByStage"/> (<c>+660</c>).</summary>
	public int Auxiliary660 { get; set; }

	/// <summary>Gets or sets the masked low 6 status bits cached by <see cref="ClearEffectsByStage"/> (<c>+824</c>).</summary>
	public int ActiveMask824 { get; set; }

	/// <summary>
	/// Cleanses timed combat buff/debuff slots up through <paramref name="stage"/>, reverting associated stat
	/// adjustments and updating <see cref="ActiveMask824"/> and <see cref="Flags48"/> (<c>0x00779868</c>).
	/// </summary>
	/// <param name="stage">Progressive clear stage (<c>&lt; 0</c> only updates masks; <c>0..6</c> clears increasingly higher effect slots).</param>
	/// <returns>The masked low 6 bits written to <see cref="ActiveMask824"/>.</returns>
	[Original(0x00779868)]
	public int ClearEffectsByStage(int stage)
	{
		int flags = Flags48;
		if (stage >= 0)
		{
			if (EffectKindA == 15)
			{
				EffectValueA = 0.0f;
				flags &= ~0x03;
				EffectKindA = 0;
				EffectTimerA = 0;
			}

			if (stage > 0)
			{
				if (EffectKindB == 3)
					ClearSlotB(ref flags, revertStatA: true);

				if (stage >= 2)
				{
					if (EffectKindA == 16)
					{
						MirroredStatA = unchecked((short)(MirroredStatA + (int)((double)BaseStatA * -EffectValueA)));
						EffectValueA = 0.0f;
						flags &= ~0x03;
						EffectKindA = 0;
						EffectTimerA = 0;
					}

					if (stage >= 3)
					{
						if (EffectKindB == 18)
							ClearSlotB(ref flags, revertStatA: false);

						if (stage >= 4)
						{
							if (EffectKindB == 17)
								ClearSlotB(ref flags, revertStatA: false);

							if (stage >= 5)
							{
								if (EffectKindC == 11)
								{
									double negScale = -PrimaryScale;
									PrimaryScale = 0.0f;
									ScaledValue0 = unchecked((short)(ScaledValue0 + (int)((double)BaseValue0 * negScale)));
									ScaledSpan = unchecked((short)(ScaledSpan + (int)(negScale * BaseSpan)));
									EffectKindC = 0;
									EffectTimerC = 0;
								}

								if (EffectKindD == 12)
								{
									ScaledStatC = unchecked((short)(ScaledStatC + (int)((double)BaseStatC * -SecondaryScale)));
									SecondaryScale = 0.0f;
									EffectKindD = 0;
									EffectTimerD = 0;
								}

								if (stage >= 6 && EffectKindB == 2)
									ClearSlotB(ref flags, revertStatA: true);
							}
						}
					}
				}
			}
		}

		Auxiliary656 = 0.0f;
		int masked = flags & 0x3F;
		ActiveMask824 = masked;
		Flags48 = flags & ~0x4000;
		Auxiliary652 = 0;
		Auxiliary660 = 0;
		return masked;
	}

	private void ClearSlotB(ref int flags, bool revertStatA)
	{
		if (revertStatA)
			MirroredStatA = unchecked((short)(MirroredStatA + (int)((double)BaseStatA * -EffectValueB)));
		EffectValueB = 0.0f;
		flags &= ~0x3C;
		EffectKindB = 0;
		EffectTimerB = 0;
	}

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
