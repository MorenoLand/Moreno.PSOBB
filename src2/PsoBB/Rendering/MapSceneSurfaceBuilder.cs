using PsoBB.Graphics;
using PsoBB.Graphics.Textures;
using PsoBB.Imaging;
using PsoBB.Scene;

namespace PsoBB.Rendering;

/// <summary>
/// Converts a loaded map floor into <see cref="SceneSurface"/> lists: one triangle-strip surface per map index buffer, in chunk, tree, node and index order.
/// </summary>
/// <remarks>
/// This is a partial conversion of the original map draw path, not a port of one address. The node walk reproduces <c>0x00831D40</c>; the chunk transform follows <c>0x008061E0</c>; the index-buffer pass split follows the flags read by <c>0x008355E4</c>, <c>0x008356F4</c> and <c>0x00835160</c>; the texture ordinal is the stage-zero argument applied by <c>0x0081A588</c>. The builder does not create the original Direct3D vertex and index buffers, does not apply `.tam` texture animation, and does not reproduce the original room-visibility, lighting, fog or material branches. Those boundaries are listed in <c>docs/map-scene.md</c>.
/// </remarks>
public sealed class MapSceneSurfaceBuilder : IDisposable
{
	private readonly TextureCache _textures;
	private readonly IReadOnlyList<XvmTexture> _archive;
	private readonly Dictionary<uint, TextureRequest> _requests = [];
	private List<SceneSurface> _opaque = [];
	private List<SceneSurface> _alphaTested = [];
	private List<SceneSurface> _transparent = [];
	private uint _sourceBlend = RenderStateId.BlendSourceAlpha;
	private uint _destinationBlend = RenderStateId.BlendInverseSourceAlpha;
	private bool _disposed;

	/// <summary>
	/// Creates a builder over a texture cache and the map's decoded texture archive.
	/// </summary>
	/// <param name="textures">The cache that uploads and retains stage-zero textures.</param>
	/// <param name="archive">The map texture list in file order, or an empty list when the map has no texture archive.</param>
	public MapSceneSurfaceBuilder(TextureCache textures, IReadOnlyList<XvmTexture> archive)
	{
		ArgumentNullException.ThrowIfNull(textures);
		ArgumentNullException.ThrowIfNull(archive);
		_textures = textures;
		_archive = archive;
	}

	/// <summary>
	/// Builds the drawable scene for a camera.
	/// </summary>
	/// <param name="scene">The loaded map floor.</param>
	/// <param name="camera">The camera the scene is submitted with.</param>
	/// <returns>The opaque, alpha-tested and blended surfaces.</returns>
	/// <exception cref="SceneFormatException">A mesh references a vertex buffer, format, stride or index that cannot be drawn.</exception>
	public RenderScene Build(MapScene scene, SceneCamera camera)
	{
		ArgumentNullException.ThrowIfNull(scene);
		ObjectDisposedException.ThrowIf(_disposed, this);
		_opaque = [];
		_alphaTested = [];
		_transparent = [];
		_sourceBlend = RenderStateId.BlendSourceAlpha;
		_destinationBlend = RenderStateId.BlendInverseSourceAlpha;
		foreach (MapRenderChunk chunk in scene.Geometry.Chunks)
		{
			TransformationStack stack = new();
			stack.Translate(chunk.Position);
			stack.RotateEuler(chunk.RotationX, chunk.RotationY, chunk.RotationZ, true);
			foreach (MapMeshTree tree in chunk.StaticMeshTrees)
				if (tree.RootNode is not null)
					WalkNode(stack, tree.RootNode, mesh => AddMesh(stack, mesh));
			foreach (MapAnimatedMeshTree tree in chunk.AnimatedMeshTrees)
				if (tree.RootNode is not null)
					WalkNode(stack, tree.RootNode, mesh => AddMesh(stack, mesh));
		}
		return new RenderScene { Camera = camera, Opaque = _opaque, AlphaTested = _alphaTested, Transparent = _transparent };
	}

	/// <inheritdoc/>
	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		foreach (TextureRequest request in _requests.Values)
			request.Dispose();
		_requests.Clear();
	}

	[Original(0x00831D40, "model_node_walk")]
	private static void WalkNode(TransformationStack stack, MapMeshNode node, Action<MapMesh> draw)
	{
		uint flags = node.EvaluationFlags;
		if ((flags & 7) == 7)
		{
			if ((flags & 8) == 0 && node.Mesh is not null)
				draw(node.Mesh);
			if (node.Child is not null)
				WalkNode(stack, node.Child, draw);
		}
		else
		{
			stack.PushCopy();
			try
			{
				if ((flags & 1) == 0)
					stack.Translate(node.Position);
				if ((flags & 2) == 0)
					stack.RotateEuler(node.RotationX, node.RotationY, node.RotationZ, (flags & 0x20) != 0);
				if ((flags & 4) == 0)
					stack.Scale(node.Scale);
				if ((flags & 8) == 0 && node.Mesh is not null)
					draw(node.Mesh);
				if (node.Child is not null)
					WalkNode(stack, node.Child, draw);
			}
			finally
			{
				stack.Pop();
			}
		}
		if (node.Next is not null)
			WalkNode(stack, node.Next, draw);
	}

	private void AddMesh(TransformationStack stack, MapMesh mesh)
	{
		AddOpaqueSurfaces(stack, mesh);
		AddAlphaSurfaces(stack, mesh);
	}

	private void AddOpaqueSurfaces(TransformationStack stack, MapMesh mesh)
	{
		foreach (MapIndexBuffer buffer in mesh.IndexBuffers)
		{
			UpdateBlendState(buffer);
			_opaque.Add(CreateSurface(stack, mesh, buffer, _sourceBlend, _destinationBlend, out _));
		}
	}

	private void AddAlphaSurfaces(TransformationStack stack, MapMesh mesh)
	{
		foreach (MapIndexBuffer buffer in mesh.AlphaIndexBuffers)
		{
			bool blended = UpdateBlendState(buffer);
			SceneSurface surface = CreateSurface(stack, mesh, buffer, _sourceBlend, _destinationBlend, out bool hasTexture);
			MapVertexBuffer vertices = mesh.VertexBuffers[(int)buffer.VertexBufferIndex];
			bool textureReady = !hasTexture || surface.Texture is not null;
			bool depthWriting = (vertices.VertexFormat & 0x10000) == 0;
			if (blended && textureReady && depthWriting)
				_alphaTested.Add(surface);
			else
				_transparent.Add(surface);
		}
	}

	private SceneSurface CreateSurface(TransformationStack stack, MapMesh mesh, MapIndexBuffer buffer, uint source, uint destination, out bool hasTexture)
	{
		if (buffer.VertexBufferIndex >= mesh.VertexBuffers.Count)
			throw new SceneFormatException($"An index buffer selects vertex buffer {buffer.VertexBufferIndex} of a {mesh.VertexBuffers.Count}-entry mesh table.", 0);
		MapVertexBuffer vertices = mesh.VertexBuffers[(int)buffer.VertexBufferIndex];
		if (vertices.Stride == 0 || vertices.Stride > int.MaxValue)
			throw new SceneFormatException($"A map vertex buffer has invalid stride {vertices.Stride}.", 0);
		if (!MapVertexFormat.TryToDirect3D(vertices.VertexFormat, out uint vertexFormat))
			throw new SceneFormatException($"A map vertex buffer uses unsupported format 0x{vertices.VertexFormat:X8}.", 0);
		foreach (ushort index in buffer.Indices)
			if (index >= vertices.Count)
				throw new SceneFormatException($"A map index {index} exceeds the {vertices.Count}-vertex buffer.", 0);
		TextureRequest? texture = ResolveTexture(buffer, out hasTexture);
		return new SceneSurface
		{
			Vertices = vertices.Data,
			Stride = (int)vertices.Stride,
			VertexFormat = vertexFormat,
			Primitive = PrimitiveType.TriangleStrip,
			Indices = buffer.IndicesMemory,
			Transform = stack.Current,
			Texture = texture?.Texture,
			SourceBlend = source,
			DestinationBlend = destination,
		};
	}

	private TextureRequest? ResolveTexture(MapIndexBuffer buffer, out bool hasTexture)
	{
		hasTexture = false;
		foreach (MapRenderStateArgument argument in buffer.Arguments)
			if (argument.State == MapRenderStateArgument.TextureState)
			{
				hasTexture = true;
				if (argument.First >= _archive.Count)
					return null;
				XvmTexture texture = _archive[(int)argument.First];
				if (_requests.TryGetValue(texture.GlobalIndex, out TextureRequest? cached))
					return cached;
				TextureRequest? request = _textures.Acquire(texture);
				if (request is not null)
					_requests.Add(texture.GlobalIndex, request);
				return request;
			}
		return null;
	}

	private bool UpdateBlendState(MapIndexBuffer buffer)
	{
		bool blended = true;
		foreach (MapRenderStateArgument argument in buffer.Arguments)
			if (argument.State == MapRenderStateArgument.BlendState)
			{
				_sourceBlend = argument.First;
				_destinationBlend = argument.Second;
				blended = argument.Second != 1 || (argument.First != 4 && argument.First != 1);
			}
		return blended;
	}
}
