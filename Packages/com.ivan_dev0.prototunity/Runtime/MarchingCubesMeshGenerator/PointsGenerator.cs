using System;
using System.Runtime.InteropServices;
using PrototUnity.PointsGenerators;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Experimental.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public class PointsGenerator : MonoBehaviour {
		[SerializeField] private AbstractTextureGenerator[] textureGenerators;
		[SerializeField] private AbstractTextureUpdater[] textureUpdaters;
		[SerializeField] private Vector3Int numPointsPerAxis;
		[SerializeField] private Vector3 boundSize = Vector3.one;
		
		[SerializeField] private ComputeShader editTexture;

		private int kernel;
		
		public Vector3 BoundSize => boundSize;
		public Vector3Int NumPointsPerAxis => numPointsPerAxis;
		
		public enum GenerationType {
			Generate, // The first generation of all points
			Terraform, // The user edited points with a brush
			Update, // A texture updater changed points, for example, a simulation
			Load, // The points came from a saved state
		}
		
		public event UnityAction<TexturePointType, GenerationType> PointsGeneratedEvent = delegate { };
		
		public struct Modification {
			public readonly Vector3 position;
			public readonly float before;
			public readonly float after;
		}
		
		[NonSerialized] public RenderTexture pointsBuffer;
		[NonSerialized] public RenderTexture pointsTypeBuffer;
		// Answers "was the point dug or not": 1 - the point was solid and became empty because of terraforming, 0 - otherwise
		[NonSerialized] public RenderTexture dugBuffer;
		[NonSerialized] public ComputeBuffer modifiedCellsBuffer;

		private bool WasInitialized { get; set; }
		
		private static readonly int pointsID = Shader.PropertyToID("points");
		private static readonly int typesID = Shader.PropertyToID("types");
		private static readonly int dugAreaID = Shader.PropertyToID("dugArea");
		private static readonly int typeToModifyID = Shader.PropertyToID("typeToModify");
		private static readonly int textureSizeID = Shader.PropertyToID("textureSize");
		private static readonly int modifiedCellsID = Shader.PropertyToID("modifiedCells");
		private static readonly int brushCenterID = Shader.PropertyToID("brushCenter");
		private static readonly int brushRadiusID = Shader.PropertyToID("brushRadius");
		private static readonly int deltaTimeID = Shader.PropertyToID("deltaTime");
		private static readonly int weightID = Shader.PropertyToID("weight");

		private void OnEnable() {
			kernel = editTexture.FindKernel("EditTextureMain");
		}

		private void OnDisable() {
			ReleaseBuffers();
		}

		public void Generate() {
			if (WasInitialized) {
				Debug.LogError($"{this.name} was already initialized!");
				return;
			}

			WasInitialized = true;
			pointsBuffer = TextureUtils.CreateClearTexture(
				NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z, GraphicsFormat.R32_SFloat, "PointsTexture3D"
			);
			pointsTypeBuffer = TextureUtils.CreateClearTexture(
				NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z, GraphicsFormat.R8_UInt, "PointsTypeTexture3D"
			);
			
			dugBuffer = TextureUtils.CreateClearTexture(
				pointsBuffer.width, pointsBuffer.height, pointsBuffer.volumeDepth, GraphicsFormat.R8_UInt, "DugTexture3D"
			);
			editTexture.SetTexture(kernel, pointsID, pointsBuffer);
			editTexture.SetTexture(kernel, typesID, pointsTypeBuffer);
			editTexture.SetTexture(kernel, dugAreaID, dugBuffer);
			
			var numberOfCubesPerAxis = NumPointsPerAxis - Vector3Int.one;
			var numVoxels = numberOfCubesPerAxis.x * numberOfCubesPerAxis.y * numberOfCubesPerAxis.z;

			modifiedCellsBuffer = new ComputeBuffer(numVoxels, Marshal.SizeOf<Modification>(), ComputeBufferType.Append);
			editTexture.SetBuffer(kernel, modifiedCellsID, modifiedCellsBuffer);
			
			foreach (var textureGenerator in textureGenerators) { 
				textureGenerator.GenerateTexture(pointsBuffer, pointsTypeBuffer); 
			}
			
			// A renderer of one type depends on the other types (for example, water covers the ground).
			// So the events start only after all textures are generated.
			foreach (var textureGenerator in textureGenerators) {
				PointsGeneratedEvent.Invoke(textureGenerator.PointType, GenerationType.Generate);
			}
		}
		
		public void Terraform(Vector3 point, TexturePointType type, float terraformWeight, float terraformRadius) {
			var boundsSize = BoundSize;
			var textureSize = NumPointsPerAxis;
			var worldSizeInOnePixel = VectorUtils.Divide(boundsSize, textureSize);
			var terraformPixelRadius = VectorUtils.Divide(terraformRadius, worldSizeInOnePixel).CeilToInt();
			var texturePosition = GetTexturePosition(point, textureSize, boundsSize);
			editTexture.SetInt(typeToModifyID, (int) type);
			editTexture.SetInts(textureSizeID, textureSize.x, textureSize.y, textureSize.z);
			editTexture.SetInts(brushCenterID, texturePosition.x, texturePosition.y, texturePosition.z);
			editTexture.SetInts(brushRadiusID, terraformPixelRadius.x, terraformPixelRadius.y, terraformPixelRadius.z);
			editTexture.SetFloat(deltaTimeID, Time.deltaTime);
			editTexture.SetFloat(weightID, terraformWeight);
			
			ComputeHelper.Dispatch(editTexture, textureSize.x, textureSize.y, textureSize.z, kernel);
		
			PointsGeneratedEvent.Invoke(type, GenerationType.Terraform);
			modifiedCellsBuffer.SetCounterValue(0);
		}

		private void Update() {
			if (!WasInitialized) return;
			if (textureUpdaters == null) return;
			foreach (var textureUpdater in textureUpdaters) {
				textureUpdater.UpdateTexture(pointsBuffer, pointsTypeBuffer); 
			}
			
			foreach (var textureUpdater in textureUpdaters) {
				PointsGeneratedEvent.Invoke(textureUpdater.PointType, GenerationType.Update);
			}
		}
		
		private static Vector3Int GetTexturePosition(Vector3 worldPosition, Vector3Int textureSize, Vector3 cubeSize) {
			var textureNormalizedCoordinates = VectorUtils.Divide(worldPosition + (cubeSize * 0.5f), cubeSize).Clamp01();
			return Vector3.Scale(textureNormalizedCoordinates, textureSize - Vector3Int.one).RoundToInt();
		}
		
		private void ReleaseBuffers() {
			pointsBuffer.Release();
			dugBuffer.Release();
			modifiedCellsBuffer.Release();
		}
		
		public interface ISaveData {}
		private class SaveData : ISaveData {
			private readonly RenderTexture points;
			private readonly RenderTexture dug;
			
			public SaveData(RenderTexture points, RenderTexture dug) {
				this.points = Copy(points);
				this.dug = Copy(dug);
			}
			
			public RenderTexture GetPoints() => Copy(points);
			public RenderTexture GetDug() => Copy(dug);

			private static RenderTexture Copy(RenderTexture texture) {
				var copy = new RenderTexture(texture);
				copy.Create();
				Graphics.CopyTexture(texture, copy);
				return copy;
			}
		}

		public ISaveData Save() {
			return new SaveData(pointsBuffer, dugBuffer);
		}

		public void Load(ISaveData data) {
			var saveData = (SaveData) data;
			pointsBuffer.Release();
			dugBuffer.Release();
			pointsBuffer = saveData.GetPoints();
			dugBuffer = saveData.GetDug();
			foreach (TexturePointType type in Enum.GetValues(typeof(TexturePointType))) {
				PointsGeneratedEvent.Invoke(type, GenerationType.Load);
			}
		}
	}
}