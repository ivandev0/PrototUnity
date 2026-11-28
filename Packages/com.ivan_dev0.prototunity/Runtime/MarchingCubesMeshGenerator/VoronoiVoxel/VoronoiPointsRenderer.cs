using System.Runtime.InteropServices;
using PrototUnity.PointsGenerators.Utils;
using PrototUnity.Utils;
using PrototUnity.VoronoiGenerator;
using UnityEngine;
using UnityEngine.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator.VoronoiVoxel {
	public class VoronoiPointsRenderer : AbstractPointsRenderer {
		[SerializeField] private AbstractVoronoiComputeGenerator voronoiGenerator;
		[SerializeField] private ComputeShader voxelShader;
		
		[SerializeField] private ComputeShader voronoiShader;
		[SerializeField] private Material voronoiMaterial;
		
		private int NumVoxels => NumPointsPerAxis.x * NumPointsPerAxis.y * NumPointsPerAxis.z;
		
		private struct Voxel {
			private Vector3Int id;
		}

		private ComputeBuffer voxelCountBuffer;
		private ComputeBuffer voxelsBuffer;
		private Texture3D colorTexture;

		private Mesh voronoiMesh;

		private static readonly int voxelsID = Shader.PropertyToID("voxels");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");
		private static readonly int colorsID = Shader.PropertyToID("colors");
		private static readonly int cellsID = Shader.PropertyToID("cells");
		private static readonly int verticesID = Shader.PropertyToID("vertices");
		private static readonly int idsToRenderID = Shader.PropertyToID("idsToRender");

		private void Start() {
			if (voronoiGenerator.Size != NumPointsPerAxis) {
				Debug.LogError($"Voronoi generator size {voronoiGenerator.Size} does not match size from point generator {NumPointsPerAxis}");
			}
		}

		protected override void BeforePointGeneration() {
			voronoiGenerator.Generate();
			CreateBuffers();
		}

		private void CreateBuffers() {
			voxelCountBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
			voxelsBuffer = new ComputeBuffer(NumVoxels, Marshal.SizeOf(typeof(Voxel)), ComputeBufferType.Append);
			
			voronoiMaterial.enableInstancing = true;
			voronoiMaterial.SetBuffer(idsToRenderID, voxelsBuffer);
			colorTexture = RandomColorProvider.CreateColors(0, NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z);
			voronoiMaterial.SetTexture(colorsID, colorTexture);
			voronoiMaterial.SetVector(numPointsPerAxisID, new Vector3(NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z));
			voronoiMaterial.SetBuffer(cellsID, voronoiGenerator.VoronoiCellsBuffer);
			voronoiMaterial.SetBuffer(verticesID, voronoiGenerator.VoronoiVerticesBuffer);
			
			CreateVoxelEmptyMesh();
		}

		private void CreateVoxelEmptyMesh() {
			voronoiMesh = new Mesh(); 
			var verticesCount = 255;
			var vertices = new Vector3[verticesCount];
			var triangles = new int[verticesCount];
			for (var i = 0; i < verticesCount; i++) {
				vertices[i] = Vector3.zero;
				triangles[i] = i;
			}
			voronoiMesh.SetVertices(vertices);
			voronoiMesh.SetTriangles(triangles, 0);
		}

		protected override void AfterPointGeneration() {
			InitTextures();
			GenerateVoxels();
		}

		private void InitTextures() {
			voxelShader.SetTexture(0, pointsID, pointsGenerator.pointsBuffer);
			voxelShader.SetTexture(0, typesID, pointsGenerator.pointsTypeBuffer);
			voxelShader.SetTexture(0, dugAreaID, pointsGenerator.dugBuffer);
		}

		private void GenerateVoxels() {
			var numVoxels = NumPointsPerAxis;
			voxelsBuffer.SetCounterValue(0);
			voxelShader.SetBuffer(0, voxelsID, voxelsBuffer);
			voxelShader.SetInts(numPointsPerAxisID, numVoxels.x, numVoxels.y, numVoxels.z);
			voxelShader.SetInt(typeToRenderID, (int) pointTypeToRender);
			voxelShader.SetBool(showOnlyCavesID, false);
			ComputeHelper.Dispatch(voxelShader, numVoxels.x, numVoxels.y, numVoxels.z);
		}

		private void Update() {
			Render();
		}

		private void Render() {
			if (voxelsBuffer == null) return;
			ComputeBuffer.CopyCount(voxelsBuffer, voxelCountBuffer, 0);
			int[] voxelCountArray = { 0 };
			voxelCountBuffer.GetData(voxelCountArray);
			var voxelsAmount = voxelCountArray[0];
			
			var rp = new RenderParams(voronoiMaterial) {
				worldBounds = new Bounds(Vector3.zero, BoundSize * 1.1f),
				shadowCastingMode = ShadowCastingMode.On,
				receiveShadows = true,
				matProps = new MaterialPropertyBlock()
			};
			var commandCount = 1;
			var commandBuf = new GraphicsBuffer(
				GraphicsBuffer.Target.IndirectArguments,
				commandCount,
				GraphicsBuffer.IndirectDrawIndexedArgs.size
			);
			var commandData = new GraphicsBuffer.IndirectDrawIndexedArgs[commandCount];
			commandData[0].indexCountPerInstance = voronoiMesh.GetIndexCount(0);
			commandData[0].instanceCount = (uint) voxelsAmount;
			commandBuf.SetData(commandData);
			Graphics.RenderMeshIndirect(rp, voronoiMesh, commandBuf, commandCount);

		}

		protected override void ReleaseBuffers() {
			voxelCountBuffer?.Release();
			voxelsBuffer?.Release();
			Destroy(colorTexture);
		}
	}
}