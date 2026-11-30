using System.Runtime.InteropServices;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;

namespace PrototUnity.MarchingCubesMeshGenerator.MeshVoxel {
	public class VoxelBuilder : AbstractVoxelBuilder {
		[SerializeField] private ComputeShader voxelBuilder;
		
		private struct Voxel {
			private Vector3Int id;
		}

		private int kernel;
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
				GenerateVoxels();
			}
		}

		private static readonly int voxelsID = Shader.PropertyToID("voxels");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");

		protected override void BeforePointGeneration() {
			kernel = voxelBuilder.FindKernel("VoxelBuilderMain");
			CreateBuffers();
		}

		private void CreateBuffers() {
			modifiedCellsCountBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
			
			var numVoxels = NumPointsPerAxis.x * NumPointsPerAxis.y * NumPointsPerAxis.z;
			voxelsBuffer = new ComputeBuffer(numVoxels, Marshal.SizeOf(typeof(Voxel)), ComputeBufferType.Append);
		}

		protected override void AfterPointGeneration(PointsGenerator.GenerationType generationType) {
			InitTextures();
			GenerateVoxels();
			if (generationType == PointsGenerator.GenerationType.Terraform) {
				GenerateModifiedVoxels();
			}
		}

		private void InitTextures() {
			voxelBuilder.SetTexture(kernel, pointsID, pointsGenerator.pointsBuffer);
			voxelBuilder.SetTexture(kernel, typesID, pointsGenerator.pointsTypeBuffer);
			voxelBuilder.SetTexture(kernel, dugAreaID, pointsGenerator.dugBuffer);
		}

		private void GenerateVoxels() {
			voxelsBuffer.SetCounterValue(0);
			voxelBuilder.SetBuffer(kernel, voxelsID, voxelsBuffer);
			voxelBuilder.SetInts(numPointsPerAxisID, NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z);
			voxelBuilder.SetBool(showOnlyCavesID, showOnlyCaves);
			voxelBuilder.SetInt(typeToRenderID, (int)pointTypeToRender);

			ComputeHelper.Dispatch(voxelBuilder, NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z, kernel);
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