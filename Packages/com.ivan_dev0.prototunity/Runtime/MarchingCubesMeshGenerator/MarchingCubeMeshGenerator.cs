using System;
using System.Runtime.InteropServices;
using PrototUnity.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace PrototUnity.MarchingCubesMeshGenerator {
	public class MarchingCubeMeshGenerator : MonoBehaviour {
		[SerializeField] private PointsGenerator pointsGenerator;
		[SerializeField] private ComputeShader triangleShader;
		
		public event UnityAction<Mesh> MeshChangedEvent = delegate {};
		
		private ComputeBuffer trianglesBuffer;
		private ComputeBuffer triCountBuffer;
		
		private static readonly int pointsID = Shader.PropertyToID("points");
		private static readonly int trianglesID = Shader.PropertyToID("triangles");
		private static readonly int numPointsPerAxisID = Shader.PropertyToID("numPointsPerAxis");
		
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
			pointsGenerator.PointsGeneratedEvent += OnPointsGenerated;
		}

		private void OnDisable() {
			pointsGenerator.PointsGeneratedEvent -= OnPointsGenerated;
			ReleaseBuffers();
		}

		private void OnPointsGenerated() {
			GenerateMesh(pointsGenerator.pointsBuffer, pointsGenerator.NumPointsPerAxis, pointsGenerator.BoundSize);
		}

		private void GenerateMesh(RenderTexture pointsBuffer, int NumPointsPerAxis, Vector3 BoundSize) {
			InitTextures(pointsBuffer, NumPointsPerAxis);
			GenerateTriangles(NumPointsPerAxis);
			var newMesh = GenerateMarchingMesh(NumPointsPerAxis, BoundSize);
			MeshChangedEvent.Invoke(newMesh);
		}

		private void InitTextures(RenderTexture pointsBuffer, int NumPointsPerAxis) {
			triangleShader.SetInts(numPointsPerAxisID, NumPointsPerAxis, NumPointsPerAxis, NumPointsPerAxis);
			triangleShader.SetTexture(0, pointsID, pointsBuffer);
			
			var numberOfCubesPerAxis = NumPointsPerAxis - 1;
			var numVoxels = numberOfCubesPerAxis * numberOfCubesPerAxis * numberOfCubesPerAxis;
			var maxTriangleCount = numVoxels * 5;
			trianglesBuffer = new ComputeBuffer(maxTriangleCount, Marshal.SizeOf(typeof(Triangle)), ComputeBufferType.Append);
			triangleShader.SetBuffer(0, trianglesID, trianglesBuffer);
			
			triCountBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
		}
		
		private void GenerateTriangles(int NumPointsPerAxis) {
			var numberOfCubesPerAxis = NumPointsPerAxis - 1;
			trianglesBuffer.SetCounterValue(0);
			ComputeHelper.Dispatch(triangleShader, numberOfCubesPerAxis, numberOfCubesPerAxis, numberOfCubesPerAxis);
		}

		private Mesh GenerateMarchingMesh(int NumPointsPerAxis, Vector3 BoundSize) {
			// Get number of triangles in the triangle buffer
			ComputeBuffer.CopyCount(trianglesBuffer, triCountBuffer, 0);
			int[] triCountArray = { 0 };
			triCountBuffer.GetData(triCountArray);
			var numTris = triCountArray[0];

			// Get triangle data from shader
			var tris = new Triangle[numTris];
			trianglesBuffer.GetData(tris, 0, 0, numTris);

			var mesh = new Mesh {
				indexFormat = IndexFormat.UInt32
			};
			var vertices = new Vector3[numTris * 3];
			var meshTriangles = new int[numTris * 3];

			for (var i = 0; i < numTris; i++) {
				for (var j = 0; j < 3; j++) {
					meshTriangles[i * 3 + j] = i * 3 + j;
					vertices[i * 3 + j] = Vector3.Scale(tris[i][j] / NumPointsPerAxis, BoundSize);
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
		}
	}
}