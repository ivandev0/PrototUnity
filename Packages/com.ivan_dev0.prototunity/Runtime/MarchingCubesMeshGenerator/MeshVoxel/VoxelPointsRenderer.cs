using PrototUnity.PointsGenerators.Utils;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator.MeshVoxel {
	public class VoxelPointsRenderer : AbstractPointsRenderer {
		[SerializeField] private Material voxelMaterial;
		[SerializeField] private Mesh voxelMesh;
		[SerializeField] private bool differentHeight;
		[SerializeField] private ColorProvider colorProvider;
		[SerializeField] private ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;

		private Texture3D colorTexture;
		private Texture2D heightTexture;
		private GraphicsBuffer drawArgsBuffer;
		private MaterialPropertyBlock propertyBlock;

		public Vector3 Scale => VectorUtils.Divide(BoundSize, NumPointsPerAxis);

		private static readonly int voxelsID = Shader.PropertyToID("voxels");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");
		private static readonly int objectToWorldID = Shader.PropertyToID("_ObjectToWorld");
		private static readonly int colorsID = Shader.PropertyToID("colors");
		private static readonly int heightsID = Shader.PropertyToID("heights");

		protected override void BeforeVoxelBuilt() {
			if (colorProvider == null) colorProvider = gameObject.AddComponent<RandomColorProvider>();
			CreateBuffers();
		}

		private void CreateBuffers() {
			drawArgsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);
			drawArgsBuffer.SetData(new[] {
				new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = voxelMesh.GetIndexCount(0) }
			});

			if (!voxelMaterial.enableInstancing) {
				Debug.LogWarning($"Material {voxelMaterial.name} has disabled instancing.");
				voxelMaterial.enableInstancing = true;
			}
			
			// Runtime data goes into the property block, not into the shared material asset.
			// Otherwise, saving assets during play mode re-serializes the material and resets values.
			propertyBlock = new MaterialPropertyBlock();
			propertyBlock.SetVector(numPointsPerAxisID, (Vector3) NumPointsPerAxis);
			propertyBlock.SetInt(typeToRenderID, (int) pointTypeToRender);

			colorTexture = colorProvider.CreateColors(NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z);
			propertyBlock.SetTexture(colorsID, colorTexture);

			var voxelSize = Scale;
			var range = new Vector2(-voxelSize.x * 2, voxelSize.x * 2);
			heightTexture = differentHeight 
				? Utils.GetRandomHeights(colorTexture.width, colorTexture.height, range) 
				: Utils.GetEmptyTexture(colorTexture.width, colorTexture.height);
			propertyBlock.SetTexture(heightsID, heightTexture);
		}

		protected override void AfterVoxelBuilt(ComputeBuffer voxelsBuffer) {
			propertyBlock.SetTexture(pointsID, pointsGenerator.pointsBuffer);
			propertyBlock.SetTexture(typesID, pointsGenerator.pointsTypeBuffer);
			propertyBlock.SetBuffer(voxelsID, voxelsBuffer);
			// `CopyCount` fills `instanceCount`. Happens on GPU
			GraphicsBuffer.CopyCount(voxelsBuffer, drawArgsBuffer, sizeof(uint));
		}

		private void Update() {
			Render();
		}

		private void Render() {
			if (propertyBlock == null) return;
			propertyBlock.SetMatrix(objectToWorldID, Matrix4x4.TRS(transform.position, Quaternion.identity, Scale));
			var rp = new RenderParams(voxelMaterial) {
				worldBounds = new Bounds(Vector3.zero, BoundSize * 1.1f),
				shadowCastingMode = shadowCastingMode,
				receiveShadows = true,
				matProps = propertyBlock
			};
			Graphics.RenderMeshIndirect(rp, voxelMesh, drawArgsBuffer);
		}

		protected override void ReleaseBuffers() {
			drawArgsBuffer?.Release();
			Destroy(colorTexture);
			Destroy(heightTexture);
		}
	}
}