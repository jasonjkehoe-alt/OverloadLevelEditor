using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenTK;
using AssetStudio;
using Vector3 = OpenTK.Vector3;

namespace OverloadLevelEditor
{
	// Diagnostic: dumps the prefab-space bounding boxes of Overload door prefabs
	// (entity_door_*) so door placement can be verified against real geometry.
	static class DoorBoundsDumper
	{
		public static void Dump(string gamedir, string outPath)
		{
			var am = new AssetsManager();
			am.LoadFiles(new[] {
				Path.Combine(gamedir, "Overload_Data", "resources.assets"),
				Path.Combine(gamedir, "Overload_Data", "sharedassets0.assets")
			});
			using (var w = new StreamWriter(outPath)) {
				w.WriteLine("=== ASSETS DUMP ===");
				foreach (var file in am.assetsFileList) {
					w.WriteLine($"-- File: {file.originalPath ?? file.fileName} --");
					foreach (var obj in file.Objects) {
						if (obj.type == ClassIDType.Material) {
							var mat = (Material)obj;
							Shader shader;
							mat.m_Shader.TryGet(out shader);
							string shName = shader?.m_Name ?? "(null)";
							w.WriteLine($"MATERIAL: {mat.m_Name} | SHADER: {shName}");
						} else if (obj.type == ClassIDType.GameObject) {
							var go = (GameObject)obj;
							if (go.m_Name.StartsWith("entity_prop_", StringComparison.OrdinalIgnoreCase)) {
								var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
								var lines = new List<string>();
								Walk(go.m_Transform, Matrix4.Identity, ref min, ref max, lines, 0, true);
								w.WriteLine($"== {go.m_Name}  min={Fmt(min)} max={Fmt(max)} size={Fmt(max - min)}");
								foreach (var l in lines) w.WriteLine(l);
							}
						}
					}
				}
			}
		}

		static string Fmt(Vector3 v) { return $"({v.X:F3},{v.Y:F3},{v.Z:F3})"; }

		static void Walk(Transform t, Matrix4 parent, ref Vector3 min, ref Vector3 max, List<string> lines, int depth, bool isRoot)
		{
			GameObject go;
			t.m_GameObject.TryGet(out go);
			var m = isRoot ? Matrix4.Identity :
				Matrix4.CreateScale(t.m_LocalScale.ToOpenTK()) *
				Matrix4.CreateFromQuaternion(t.m_LocalRotation.ToOpenTK()) *
				Matrix4.CreateTranslation(t.m_LocalPosition.ToOpenTK());
			var world = m * parent;
			string info = $"{new string(' ', depth * 2)}- {go?.m_Name} active={go?.m_IsActive} lpos={Fmt(t.m_LocalPosition.ToOpenTK())} lscale={Fmt(t.m_LocalScale.ToOpenTK())}";
			if (go != null && go.m_MeshFilter != null) {
				Mesh mesh;
				if (go.m_MeshFilter.m_Mesh.TryGet(out mesh) && mesh.m_VertexCount > 0) {
					int vc = mesh.m_Vertices.Length == mesh.m_VertexCount * 4 ? 4 : 3;
					var lmin = new Vector3(float.MaxValue); var lmax = new Vector3(float.MinValue);
					for (int j = 0; j < mesh.m_VertexCount; j++) {
						var v = new Vector3(mesh.m_Vertices[j * vc], mesh.m_Vertices[j * vc + 1], mesh.m_Vertices[j * vc + 2]);
						v = Vector3.Transform(v, world);
						lmin = Vector3.ComponentMin(lmin, v); lmax = Vector3.ComponentMax(lmax, v);
					}
					if (go.m_IsActive) { min = Vector3.ComponentMin(min, lmin); max = Vector3.ComponentMax(max, lmax); }
					info += $" mesh={mesh.m_Name} min={Fmt(lmin)} max={Fmt(lmax)}";
				}
			}
			if (go != null && go.m_MeshRenderer != null) {
				foreach (var matPtr in go.m_MeshRenderer.m_Materials) {
					Material mat;
					if (matPtr.TryGet(out mat)) {
						info += $" mat={mat.m_Name}";
					}
				}
			}
			lines.Add(info);
			foreach (var cp in t.m_Children) {
				Transform c;
				if (cp.TryGet(out c)) Walk(c, world, ref min, ref max, lines, depth + 1, false);
			}
		}
	}
}
