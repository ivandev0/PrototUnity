using System;
using System.Runtime.InteropServices;
using PrototUnity.PointsGenerators;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public class MarchingCubeMeshGenerator : MonoBehaviour {
		[SerializeField] private PointsGenerator pointsGenerator;
		[SerializeField] private ComputeShader marchingCubesTriangles;
		[SerializeField] private TexturePointType pointType = TexturePointType.Ground;
		
		public event UnityAction<Mesh> MeshChangedEvent = delegate {};

		private int kernel;
		private ComputeBuffer trianglesBuffer;
		private ComputeBuffer triCountBuffer;
		private Mesh mesh;
		
		private Vector3 BoundSize => pointsGenerator.BoundSize;
		private Vector3Int NumPointsPerAxis => pointsGenerator.NumPointsPerAxis;
		
		private static readonly int pointsID = Shader.PropertyToID("points");
		private static readonly int typesID = Shader.PropertyToID("types");
		private static readonly int trianglesID = Shader.PropertyToID("triangles");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");
		private static readonly int typeToHandleID = Shader.PropertyToID("typeToHandle");
		
		private const bool useAsync = true;

		private GenerationState generationState = GenerationState.Idle;
		private enum GenerationState {
			Idle, // No generation is running
			Generating, // A generation is running, waiting for `trianglesBuffer`
			GeneratingOutdated, // A generation is running, but points changed after it started, so new mesh will be outdated
		}

		private struct Triangle {
			private Vector3 vertexC;
			private Vector3 vertexB;
			private Vector3 vertexA;

			public Vector3 this[int i]
			{
				get
				{
					return i switch {
						0 => vertexA,
						1 => vertexB,
						2 => vertexC,
						_ => throw new ArgumentOutOfRangeException($"{i}")
					};
				}
			}
		}

		private void OnEnable() {
			InitBuffer();
			pointsGenerator.PointsGeneratedEvent += OnPointsGenerated;
		}

		private void OnDisable() {
			pointsGenerator.PointsGeneratedEvent -= OnPointsGenerated;
			ReleaseBuffers();
		}

		private void OnPointsGenerated(TexturePointType texturePointType, PointsGenerator.GenerationType generationType) {
			if (pointType != texturePointType) return;
			if (!this || !isActiveAndEnabled) return;
			switch (generationState) {
				case GenerationState.Idle: 
					generationState = GenerationState.Generating;
					GenerateMesh(pointsGenerator.pointsBuffer, pointsGenerator.pointsTypeBuffer, generationType);
					break;
				case GenerationState.Generating:
					// We are in generation process. Queue regeneration when finished.
					generationState = GenerationState.GeneratingOutdated;
					break;
				case GenerationState.GeneratingOutdated:
					// Regeneration is already scheduled and will run after finish.
					break;
			}
		}

		private void InitBuffer() {
			kernel = marchingCubesTriangles.FindKernel("MarchingCubesTrianglesMain");
			var numberOfCubesPerAxis = NumPointsPerAxis - Vector3Int.one;
			var numVoxels = numberOfCubesPerAxis.x * numberOfCubesPerAxis.y * numberOfCubesPerAxis.z;
			var maxTriangleCount = numVoxels * 5;
			trianglesBuffer = new ComputeBuffer(maxTriangleCount, Marshal.SizeOf(typeof(Triangle)), ComputeBufferType.Append);
			marchingCubesTriangles.SetBuffer(kernel, trianglesID, trianglesBuffer);
			marchingCubesTriangles.SetInt(typeToHandleID, (int) pointType);
			triCountBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
		}

		private async void GenerateMesh(RenderTexture pointsBuffer, RenderTexture types, PointsGenerator.GenerationType generationType) {
			InitTextures(pointsBuffer, types);
			GenerateTriangles();
			var newMesh = useAsync ? await GenerateMarchingMeshAsync() : GenerateMarchingMesh();
			MeshChangedEvent.Invoke(newMesh);
			
			if (mesh != null) Destroy(mesh);
			mesh = newMesh;

			var isOutdated = generationState == GenerationState.GeneratingOutdated;
			generationState = GenerationState.Idle;
			if (isOutdated) {
				OnPointsGenerated(pointType, generationType);
			}
		}

		private void InitTextures(RenderTexture pointsBuffer, RenderTexture types) {
			marchingCubesTriangles.SetInts(numPointsPerAxisID, NumPointsPerAxis.x, NumPointsPerAxis.y, NumPointsPerAxis.z);
			marchingCubesTriangles.SetTexture(kernel, pointsID, pointsBuffer);
			marchingCubesTriangles.SetTexture(kernel, typesID, types);
		}
		
		private void GenerateTriangles() {
			var numberOfCubesPerAxis = NumPointsPerAxis - Vector3Int.one;
			trianglesBuffer.SetCounterValue(0);
			ComputeHelper.Dispatch(marchingCubesTriangles, numberOfCubesPerAxis.x, numberOfCubesPerAxis.y, numberOfCubesPerAxis.z, kernel);
		}

		private async Awaitable<Mesh> GenerateMarchingMeshAsync() {
			// Get number of triangles in the triangle buffer
			ComputeBuffer.CopyCount(trianglesBuffer, triCountBuffer, 0);
			var countRequest = await AsyncGPUReadback.RequestAsync(triCountBuffer);
			var numTris = countRequest.GetData<int>()[0];
			if (numTris == 0) {
				return BuildMesh(default);
			}

			// Get triangle data from shader
			if (!this || !isActiveAndEnabled) return BuildMesh(default);
			var trianglesRequest = await AsyncGPUReadback.RequestAsync(trianglesBuffer, numTris * Marshal.SizeOf(typeof(Triangle)), 0);
			var tris = trianglesRequest.GetData<Triangle>();

			return BuildMesh(tris.AsReadOnlySpan());
		}
		
		private Mesh GenerateMarchingMesh() {
			// Get number of triangles in the triangle buffer
			ComputeBuffer.CopyCount(trianglesBuffer, triCountBuffer, 0);
			int[] triCountArray = { 0 };
			triCountBuffer.GetData(triCountArray);
			var numTris = triCountArray[0];

			// Get triangle data from shader
			var tris = new Triangle[numTris];
			trianglesBuffer.GetData(tris, 0, 0, numTris);

			return BuildMesh(tris);
		}

		private Mesh BuildMesh(ReadOnlySpan<Triangle> tris) {
			var numTris = tris.Length;
			var mesh = new Mesh {
				indexFormat = IndexFormat.UInt32
			};
			var vertices = new Vector3[numTris * 3];
			var meshTriangles = new int[numTris * 3];

			for (var i = 0; i < numTris; i++) {
				for (var j = 0; j < 3; j++) {
					meshTriangles[i * 3 + j] = i * 3 + j;
					vertices[i * 3 + j] = Vector3.Scale(VectorUtils.Divide(tris[i][j], NumPointsPerAxis), BoundSize);
				}
			}

			mesh.vertices = vertices;
			mesh.triangles = meshTriangles;

			mesh.RecalculateNormals();

			return mesh;
		}

		private void ReleaseBuffers() {
			triCountBuffer.Release();
			trianglesBuffer.Release();
			if (mesh != null) Destroy(mesh);
		}
	}
}