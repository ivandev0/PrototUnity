using System.Runtime.InteropServices;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;

namespace PrototUnity.MarchingCubesMeshGenerator.MeshVoxel {
	public class VoxelBuilder : AbstractVoxelBuilder {
		[SerializeField] private ComputeShader voxelShader;
		
		private struct Voxel {
			private Vector3Int id;
		}

		private ComputeBuffer voxelsBuffer;
		private ComputeBuffer modifiedCellsCountBuffer;

		public event UnityAction<PointsGenerator.Modification[]> VoxelsModifiedEvent = delegate { }; 

		// If true, only the walls of caves are rendered
		private bool showOnlyCaves;
		public bool ShowOnlyCaves {
			get => showOnlyCaves;
			set {
				if (showOnlyCaves == value) return;
				showOnlyCaves = value;
				// A disabled renderer generates the voxels again in `OnEnable`
				if (!isActiveAndEnabled || !pointsGenerator.WasInitialized) return;
				GenerateVoxels();
			}
		}

		private static readonly int voxelsID = Shader.PropertyToID("voxels");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");

		protected override void BeforePointGeneration() {
			CreateBuffers();
		}

		private void CreateBuffers() {
			modifiedCellsCountBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
			
			var numVoxels = NumPointsPerAxis.x * NumPointsPerAxis.y * NumPointsPerAxis.z;
			voxelsBuffer = new ComputeBuffer(numVoxels, Marshal.SizeOf(typeof(Voxel)), ComputeBufferType.Append);
		}

		protected override void AfterPointGeneration() {
			InitTextures();
			GenerateVoxels();
			GenerateModifiedVoxels();
		}

		private void InitTextures() {
			voxelShader.SetTexture(0, pointsID, pointsGenerator.pointsBuffer);
			voxelShader.SetTexture(0, typesID, pointsGenerator.pointsTypeBuffer);
			voxelShader.SetTexture(0, dugAreaID, pointsGenerator.dugBuffer);
		}

		private void GenerateVoxels() {
			voxelsBuffer.SetCounterValue(0);
			voxelShader.SetBuffer(0, voxelsID, voxelsBuffer);
			voxelShader.SetInts(numPointsPerAxisID, NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z);
			voxelShader.SetBool(showOnlyCavesID, showOnlyCaves);
			voxelShader.SetInt(typeToRenderID, (int)pointTypeToRender);
			
			ComputeHelper.Dispatch(voxelShader, NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z);
			OnVoxelsBuilt(voxelsBuffer);
		}

		private void GenerateModifiedVoxels() {
			ComputeBuffer.CopyCount(pointsGenerator.modifiedCellsBuffer, modifiedCellsCountBuffer, 0);
			int[] modifiedVoxelCountArray = { 0 };
			modifiedCellsCountBuffer.GetData(modifiedVoxelCountArray);
			var voxelsAmount = modifiedVoxelCountArray[0];

			var modifiedData = new PointsGenerator.Modification[voxelsAmount];
			pointsGenerator.modifiedCellsBuffer.GetData(modifiedData);
			VoxelsModifiedEvent.Invoke(modifiedData);
		}

		protected override void ReleaseBuffers() {
			voxelsBuffer?.Release();
			modifiedCellsCountBuffer?.Release();
		}
	}
}