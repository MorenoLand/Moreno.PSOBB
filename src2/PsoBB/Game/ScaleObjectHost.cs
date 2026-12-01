namespace PsoBB.Game;

/// <summary>
/// The native services the scaled map objects (<see cref="SquashScaleObject"/>, <see cref="SquashScaleEmitterObject"/>,
/// <see cref="UniformScaleObject"/>, <see cref="SpinnerObject"/> and <see cref="SpinnerPart"/>) call from their
/// constructors, destructors, handlers and render steps. Native objects are passed by address.
/// </summary>
public interface IScaleObjectHost
{
	/// <summary>0x5CABA4: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The new block's address, or zero.</returns>
	uint Allocate(int size);

	/// <summary>0x5C2F74: frees an object (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void Free(uint instance);

	/// <summary>Resolves a native object address to its bytes.</summary>
	/// <param name="address">The object's address.</param>
	/// <returns>The object's bytes.</returns>
	byte[] Resolve(uint address);

	/// <summary>0x5E959C: the shared map-object base constructor (thiscall, two stack arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task (the factories pass <see cref="MapObjectContext.TaskRoot"/>).</param>
	/// <param name="argument">The placement record.</param>
	void ConstructBase(uint instance, uint parent, uint argument);

	/// <summary>0x5E61C8: the shared map-object base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyBase(uint instance);

	/// <summary>
	/// 0x5DD728: adds <paramref name="step"/> to the float at <paramref name="target"/> and clamps the result to
	/// <paramref name="limit"/> (from above for a positive step, from below otherwise) (cdecl).
	/// </summary>
	/// <param name="target">The float's address.</param>
	/// <param name="step">The signed step.</param>
	/// <param name="limit">The clamp limit.</param>
	void StepClamped(uint target, float step, float limit);

	/// <summary>0x814298: plays a positional sound (cdecl).</summary>
	/// <param name="soundId">The sound id.</param>
	/// <param name="position">The address of the source position.</param>
	/// <param name="offset">The volume offset.</param>
	/// <param name="flags">The flags.</param>
	void PlaySound(int soundId, uint position, int offset, int flags);

	/// <summary>0x831290: scales the current transform-stack matrix by the vector at <paramref name="scale"/> (thiscall on the vector).</summary>
	/// <param name="scale">The address of the three scale floats.</param>
	void ScaleCurrentMatrix(uint scale);

	/// <summary>0x82FA0C: scales the first three rows of a matrix (0 for the current one) (ecx plus three stack arguments, callee pops).</summary>
	/// <param name="matrix">The matrix address, or 0 for the current transform-stack matrix.</param>
	/// <param name="x">The first row factor.</param>
	/// <param name="y">The second row factor.</param>
	/// <param name="z">The third row factor.</param>
	void ScaleMatrixRows(uint matrix, float x, float y, float z);

	/// <summary>0x82E9E4: rotates a matrix (0 for the current one) around the X axis (ecx = matrix, edx = angle).</summary>
	/// <param name="matrix">The matrix address, or 0 for the current transform-stack matrix.</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateMatrixX(uint matrix, int angle);

	/// <summary>0x5E7F6C: the object's interaction state from its owner's flags (thiscall): -1, 0, 1 or 2.</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>The state.</returns>
	int ReadInteractionState(uint instance);

	/// <summary>0x5CC64C: creates a task under <paramref name="parent"/> linked to <paramref name="instance"/> (cdecl).</summary>
	/// <param name="parent">The parent task.</param>
	/// <param name="instance">The object's address.</param>
	/// <param name="kind">The task kind.</param>
	/// <param name="value">The task value.</param>
	void SpawnLinkedTask(uint parent, uint instance, int kind, int value);

	/// <summary>0x5E5CAC: constructs a 0x2C-byte task attached to a model (thiscall, three stack arguments).</summary>
	/// <param name="instance">The new task's address.</param>
	/// <param name="model">The model.</param>
	/// <param name="word">The 16-bit value stored at +0x1C.</param>
	/// <param name="value">The value stored at +0x20.</param>
	void ConstructAttachedTask(uint instance, uint model, ushort word, int value);

	/// <summary>0x5E3E40: the model-part base destructor (thiscall).</summary>
	/// <param name="instance">The part's address.</param>
	void DestroyPartBase(uint instance);
}

/// <summary>The globals the scaled map objects read.</summary>
public static class MapObjectContext
{
	/// <summary>Gets or sets the current render pass at <c>0x00A8D84C</c>; each render step only draws in its own pass.</summary>
	public static int RenderPass
	{
		get => MapObjectGlobals.RenderPass;
		set => MapObjectGlobals.RenderPass = value;
	}

	/// <summary>Gets or sets the root task at <c>0x00ACA36C</c> the map-object factories construct under.</summary>
	public static uint TaskRoot
	{
		get => MapObjectGlobals.ObjectManager;
		set => MapObjectGlobals.ObjectManager = value;
	}
}
