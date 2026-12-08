/*
THE COMPUTER CODE CONTAINED HEREIN IS THE SOLE PROPERTY OF REVIVAL
PRODUCTIONS, LLC ("REVIVAL").  REVIVAL, IN DISTRIBUTING THE CODE TO
END-USERS, AND SUBJECT TO ALL OF THE TERMS AND CONDITIONS HEREIN, GRANTS A
ROYALTY-FREE, PERPETUAL LICENSE TO SUCH END-USERS FOR USE BY SUCH END-USERS
IN USING, DISPLAYING,  AND CREATING DERIVATIVE WORKS THEREOF, SO LONG AS
SUCH USE, DISPLAY OR CREATION IS FOR NON-COMMERCIAL, ROYALTY OR REVENUE
FREE PURPOSES.  IN NO EVENT SHALL THE END-USER USE THE COMPUTER CODE
CONTAINED HEREIN FOR REVENUE-BEARING PURPOSES.  THE END-USER UNDERSTANDS
AND AGREES TO THE TERMS HEREIN AND ACCEPTS THE SAME BY USE OF THIS FILE.  
COPYRIGHT 2015-2020 REVIVAL PRODUCTIONS, LLC.  ALL RIGHTS RESERVED.
*/

using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Overload;
using System.Runtime.InteropServices;

namespace OverloadLevelExport
{
	public class SceneBroker : ISceneBroker, IDisposable
	{
		#region IDisposable
		bool m_disposed = false;

		~SceneBroker()
		{
			Dispose(false);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (m_disposed)
				return;

			if (disposing) {
				// Free any managed objects here.
				//
				if (m_physics != null) {
					m_physics.Dispose();
					m_physics = null;
				}
			}

			// Free any unmanaged objects here.
			//
			m_disposed = true;
		}

		public void Dispose()
		{
			// Dispose of unmanaged resources.
			Dispose(true);
			// Suppress finalization.
			GC.SuppressFinalize(this);
		}
		#endregion

		Dictionary<Guid, Dictionary<string, List<Guid>>> m_gameObjectUniverseWithComponents = new Dictionary<Guid, Dictionary<string, List<Guid>>>();
		Dictionary<Guid, Guid> m_componentToParentGameObject = new Dictionary<Guid, Guid>();
		Dictionary<Guid, string> m_componentToType = new Dictionary<Guid, string>();
		Dictionary<Guid, Dictionary<string, object>> m_gameObjectProperties = new Dictionary<Guid, Dictionary<string, object>>();
		Dictionary<Guid, Dictionary<string, object>> m_componentProperties = new Dictionary<Guid, Dictionary<string, object>>();
		Dictionary<Guid, List<Guid>> m_childLinksByParentTransformComponent = new Dictionary<Guid, List<Guid>>();
		Dictionary<Guid, List<KeyValuePair<Guid, UnityEngine.Object>>> m_assetDatabaseObjects = new Dictionary<Guid, List<KeyValuePair<Guid, UnityEngine.Object>>>();
		Dictionary<string, Guid> m_assetPathToAssetDatabaseFileGuid = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);
		Dictionary<UnityEngine.Object, Guid> m_assetObjectToAssetDatabaseFileGuid = new Dictionary<UnityEngine.Object, Guid>();
		Dictionary<object, Guid> m_assetObjectToAssetGuid = new Dictionary<object, Guid>();
		Dictionary<UnityEngine.Material, Guid> m_assetMaterials = new Dictionary<UnityEngine.Material, Guid>();
		Dictionary<string, Guid> m_customMaterialLookupNameToGuid = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, string> m_customToStockEmissiveMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, string> m_customToStockOpaqueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> m_usedStockMaterials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Guid m_flatNormalTexGuid = Guid.Empty;
		Guid m_blackTexGuid = Guid.Empty;
		Guid m_whiteTexGuid = Guid.Empty;
		Dictionary<int, Guid> m_metallicGlossTexGuids = new Dictionary<int, Guid>();

		static readonly string[] s_stockEmissiveMaterials = new string[] {
			"ind_metal_panel_01b",
			"ind_metal_panel_01d",
			"ind_metal_panel_01e",
			"ind_metal_trim_01a",
			"ind_metal_wall_01b",
			"cc_floor_01a",
			"cc_floor_01b",
			"cc_wall_04a",
			"matcen_wall_01a",
			"alien_ceiling_12b",
			"alien_walls_02a",
			"alien_walls_02c",
			"om_signs_01a",
			"om_signs_01b",
			"om_signs_01c",
			"om_signs_01e",
			"om_signs_ambient_01a",
			"om_signs_ambient_02a",
			"om_decal_sign_security_01a",
			"tn_sign_decals_01a",
			"tn_sign_decals_01b",
			"tn_sign_decals_01c",
			"tn_lights05-08_2a",
			"tn_lights05-08_2b",
			"tn_lights05-08_2c",
			"tn_lights05-08_2d",
			"tn_lights05-08_2e",
			"tn_lights05-08_2f",
			"om_decals_02a",
			"om_decals_02b-yellow",
			"om_decals_02c-cyan",
			"om_decals_02d-white",
			"tn_decals_02a",
			"tn_decals_03a",
			"tn_decals_04a",
			"utility_boxes_01a",
			"utility_boxes_01a_f",
			"utility_boxes_02a",
			"om_pipe_large_01a",
			"om_pipe_large_cap_01a",
			"tn_pipe_large_01a",
			"tn_pipe_large_01a_f",
			"tn_pipe_large_cap_01a",
			"tn_pipe_large_cap_01a_f",
			"cc_props_01a",
			"matcen_decals_01a",
			"titan_temple_cap01a",
			"titan_temple_cap01b",
			"titan_temple_panel01ce",
			"alien_decals_01a",
			"alien_decals_02a",
			"alien_decals_02b",
			"alien_decals_03e",
			"alien_decals_03g",
			"alien_decals_03j",
			"ec_light_decal_01a",
			"mat_foundryDecalLights01",
			"mat_foundryDecalLights01Y",
			"om_cavelightA_1",
			"tn_cavelightA_1",
			"tn_cavelightA_1_f",
			"mat_powerCoreA_Switch_01a",
		};

		static readonly string[] s_stockOpaqueMaterials = new string[] {
			"alien_ceiling_01a",
			"alien_ceiling_02a",
			"alien_ceiling_02b",
			"alien_ceiling_02c",
			"alien_ceiling_02d",
			"alien_ceiling_02e",
			"alien_ceiling_02f",
			"alien_ceiling_03a",
			"alien_ceiling_03b",
			"alien_ceiling_03c",
			"alien_ceiling_03d",
			"alien_ceiling_04a",
			"alien_ceiling_04b",
			"alien_ceiling_05a",
			"alien_ceiling_05b",
			"alien_ceiling_06a",
			"alien_ceiling_06b",
			"alien_ceiling_06c",
			"alien_ceiling_06d",
			"alien_ceiling_07a",
			"alien_ceiling_07b",
			"alien_ceiling_07c",
			"alien_ceiling_07d",
			"alien_ceiling_08a",
			"alien_ceiling_08b",
			"alien_ceiling_08c",
			"alien_ceiling_08d",
			"alien_ceiling_09a",
			"alien_ceiling_10a",
			"alien_ceiling_10b",
			"alien_ceiling_10c",
			"alien_ceiling_10d",
			"alien_ceiling_11a",
			"alien_ceiling_12a",
			"alien_ceiling_13a",
			"alien_ceiling_13b",
			"alien_ceiling_13c",
			"alien_ceiling_13d",
			"alien_decals_03d",
			"alien_decals_03h",
			"alien_decals_03i",
			"alien_floor_01a",
			"alien_floor_01b",
			"alien_floor_02a",
			"alien_floor_02b",
			"alien_floor_02c",
			"alien_floor_03a",
			"alien_floor_06b",
			"alien_floor_07c",
			"alien_floor_07d",
			"alien_floor_08b",
			"alien_floor_08c",
			"alien_floor_09a",
			"alien_floor_09b",
			"alien_floor_09c",
			"alien_floor_09d",
			"alien_floor_10a",
			"alien_floor_10b",
			"alien_floor_12a",
			"alien_floor_12b",
			"alien_wall_10a",
			"alien_wall_14a",
			"alien_wall_14b",
			"alien_wall_14c",
			"alien_walls_09e",
			"alien_walls_09f",
			"alien_walls_09g",
			"foundry_decalset01-A",
			"foundry_decalset01-C",
			"foundry_decalset01-D",
			"ind_foundry_ceramic_02",
			"ind_metal_panel_01f",
			"ind_metal_panel_01l",
			"ind_metal_panel_01m",
			"ind_metal_panel_01n",
			"ind_metal_panel_01p",
			"mat_FoundryCeramic01b",
			"mat_FoundryConcrete01b",
			"mat_FoundryConcrete02",
			"mat_FoundryFloor05",
			"mat_FoundryFloor_03b",
			"mat_foundryDuct01",
			"mat_foundryPipes01",
			"mat_foundry_Girders01",
			"mat_foundry_fan01",
			"warningsign_01",
			"alien_walls_01b",
			"alien_walls_01c",
			"alien_walls_02b",
			"alien_walls_03b",
			"alien_walls_08a",
			"alien_walls_09a",
			"alien_walls_09b",
			"alien_walls_09c",
			"alien_walls_09d",
			"cc_ceiling_01a",
			"cc_ceiling_01b",
			"cc_ceiling_01c",
			"cc_ceiling_01d",
			"cc_floor_01c",
			"cc_floor_02a",
			"cc_floor_02b",
			"cc_wall_01a",
			"cc_wall_02a",
			"cc_wall_03b",
			"cc_wall_03c",
			"cc_wall_03d",
			"cc_wall_03e",
			"cc_wall_03f",
			"cc_wall_05a",
			"cc_wall_06a",
			"ec_wall_01a",
			"ec_wall_01b",
			"ec_wall_01c",
			"ec_wall_01d",
			"ec_wall_02a",
			"ec_wall_03a",
			"ec_wall_05a",
			"ec_wall_05b",
			"ind_metal_ceiling_01a",
			"ind_metal_ceiling_01b",
			"ind_metal_ceiling_01c",
			"ind_metal_ceiling_01d",
			"ind_metal_ceiling_01e",
			"ind_metal_ceiling_01f",
			"ind_metal_ceiling_01g",
			"ind_metal_ceiling_01h",
			"ind_metal_ceiling_01i",
			"ind_metal_ceiling_01j",
			"ind_metal_ceiling_05a",
			"ind_metal_ceiling_06a",
			"ind_metal_ceiling_06b",
			"ind_metal_ceiling_07a",
			"ind_metal_ceiling_08a",
			"ind_metal_ceiling_09a",
			"ind_metal_ceiling_10a",
			"ind_metal_decals_01a",
			"ind_metal_decals_01b",
			"ind_metal_decals_02b",
			"ind_metal_decals_03a",
			"ind_metal_panel_01a",
			"ind_metal_panel_01c",
			"ind_metal_panel_01h",
			"ind_metal_panel_01i",
			"ind_metal_panel_01j",
			"ind_metal_panel_01k",
			"ind_metal_panel_01o",
			"ind_metal_panel_01q",
			"ind_metal_panel_01r",
			"ind_metal_wall_01a",
			"ind_metal_wall_01c",
			"ind_metal_wall_01d",
			"ind_metal_wall_01e",
			"ind_metal_wall_01f",
			"ind_metal_wall_01g",
			"ind_metal_wall_01h",
			"ind_metal_wall_03a",
			"ind_metal_wall_03b",
			"ind_metal_wall_03c",
			"ind_metal_wall_03d",
			"ind_metal_wall_03e",
			"ind_metal_wall_03f",
			"ind_metal_wall_03g",
			"ind_metal_wall_03h",
			"ind_metal_wall_03i",
			"ind_metal_wall_03j",
			"ind_metal_wall_03k",
			"ind_metal_wall_03l",
			"ind_metal_wall_03m",
			"ind_metal_wall_03n",
			"ind_metal_wall_03o",
			"ind_metal_wall_05a",
			"ind_metal_wall_06a",
			"ind_metal_wall_07a",
			"ind_metal_wall_08a",
			"ind_metal_wall_09a",
			"ind_metal_wall_10a",
			"ind_metal_wall_11a",
			"ind_metal_wall_12a",
			"ind_metal_wall_12b",
			"ind_metal_wall_12c",
			"ind_metal_wall_12d",
			"ind_metal_wall_13a",
			"ind_metal_wall_13b",
			"ind_metal_wall_13c",
			"ind_metal_wall_13d",
			"ind_metal_wall_14a",
			"ind_metal_wall_15a",
			"ind_metal_wall_16a",
			"ind_pipe_02a",
			"ind_stone_floor_01a",
			"ind_stone_floor_01b",
			"ind_stone_floor_01c",
			"ind_stone_floor_05a",
			"ind_stone_floor_06a",
			"ind_stone_floor_07a",
			"ind_stone_floor_08a",
			"ind_stone_floor_09a",
			"ind_stone_floor_10a",
			"mat_FoundryCeramic01",
			"mat_FoundryCeramic02",
			"mat_FoundryWall_07b",
			"mat_foundryDecalSet01",
			"metalbeam_01",
			"metalbeam_01a",
			"om_ceiling_01a",
			"om_ceiling_02a",
			"om_ceiling_03a",
			"om_ceiling_03b",
			"om_ceiling_03c",
			"om_ceiling_03d",
			"om_ceiling_03e",
			"om_ceiling_04a",
			"om_ceiling_05a",
			"om_ceiling_06a",
			"om_ceiling_07a",
			"om_decals_01a",
			"om_decals_03a",
			"om_floor_01a",
			"om_floor_02b",
			"om_floor_03a",
			"om_floor_03b",
			"om_floor_03c",
			"om_floor_03d",
			"om_floor_04a",
			"om_floor_05a",
			"om_floor_06a",
			"om_floor_06b",
			"om_floor_06c",
			"om_floor_06d",
			"om_floor_06e",
			"om_floor_06i",
			"om_floor_06j",
			"om_floor_06l",
			"om_floor_06m",
			"om_gas_storage_tank_01a",
			"om_pillar_01a",
			"om_wall_01a",
			"om_wall_01b",
			"om_wall_03b",
			"om_wall_03c",
			"om_wall_04a",
			"om_wall_05a",
			"om_wall_06a",
			"om_wall_07a",
			"om_wall_08a",
			"om_wall_09a",
			"om_wall_10a",
			"om_wall_11a",
			"om_wall_12a",
			"om_wall_14c",
			"om_wall_14d",
			"om_wall_15b",
			"om_wall_17a",
			"om_wall_17b",
			"om_wall_18a",
			"om_wall_18b",
			"om_wall_18c",
			"om_wall_19a",
			"om_wall_19b",
			"om_wall_20a",
			"om_wall_20b",
			"om_wall_30a",
			"om_wall_31a",
			"om_wall_32a",
			"om_wall_33a",
			"om_wall_34a",
			"om_wall_35a",
			"om_wall_36a",
			"om_wall_37a",
			"om_wall_38a",
			"om_wall_39a",
			"om_wall_40a",
			"om_wall_41a",
			"om_wall_42a",
			"om_wall_42b",
			"stripewarning_01",
			"titan_temple_cap02a",
			"titan_temple_panel01ab",
			"tn_decals_01a",
			"tn_decals_01b",
			"tn_gas_storage_tank_01a",
			"tn_gas_storage_tank_01a_f",
			"tn_lights05-08_1",
		};

		List<UnityEngine.Object> m_assetsToSerializeOnSave = new List<UnityEngine.Object>();
		OverloadLevelConvertSerializer m_serializer;
		PhysicsScene m_physics = null;

		public static SceneBroker ActiveSceneBrokerInstance = null;
		public static string CustomTexturesDir = null;

		public class TextureMetadataEntry
		{
			public bool is_metal;
			public bool is_marble;
			public bool is_light;
			public bool is_glass;
			// Sky (D3 TSKY dome / satellites / stars, texture_metadata.json "is_sky" / "is_sky_dome"): a sky is self-illuminating by definition -- it bypasses the glowing-surface gate below. is_sky_dome marks the dome texture only (it stays opaque; satellite/star discs get alpha blending).
			public bool is_sky;
			public bool is_sky_dome;
			// Optional stock-material override (texture_metadata.json "stockMaterial"): when set, RegisterMaterialIfNeeded uses this stock material instead of positional allocation.
			public string stockMaterial;
			public float[] color;
		}

		private Dictionary<string, TextureMetadataEntry> m_textureMetadata = null;

		// FIX-03 (Dec 3, 2026 -- wash-out fix): per-room / proportional
		// emission from the converter's lightmap fit (room_emission.json,
		// written by lightmap_fit.py next to the fit cache and copied
		// into LevelTextures/ by d3_build.apply_emission_variants).
		// See washout-fix-03-contract-2026-12-03.md for the schema.
		//   m_roomEmission: admitted texture name -> emission_scale
		//     (0..1; editor multiplier becomes baseMult * scale, so the
		//     effective emission is clamp(L(T), 0, 0.42)).
		//   m_roomEmissionKnown: every texture the fit measured
		//     (admitted or not). A measured-but-not-admitted texture is
		//     a false mat (borrowed light, not self-lit): scale 0, so
		//     the editor writes no emission for exactly what the fit
		//     subtracted nothing for (lights + emission = D3, no double
		//     lighting). A texture the fit never measured keeps today's
		//     flat behaviour (scale 1.0).
		//   m_roomEmissionVariants: dim-variant name
		//     "<tex>__dim<room>" -> its per-room emission_scale.
		// No sidecar file (or an unreadable / wrong-version one) leaves
		// all three empty and GetEmissionScale returns 1.0 everywhere:
		// byte-identical behaviour to before FIX-03.
		private Dictionary<string, float> m_roomEmission = null;
		private HashSet<string> m_roomEmissionKnown = null;
		private Dictionary<string, float> m_roomEmissionVariants = null;

		private void EnsureRoomEmissionLoaded()
		{
			if (m_roomEmission != null) return;
			m_roomEmission = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
			m_roomEmissionKnown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			m_roomEmissionVariants = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

			if (string.IsNullOrEmpty(CustomTexturesDir)) return;

			string sidecarPath = Path.Combine(CustomTexturesDir, "room_emission.json");
			if (!File.Exists(sidecarPath)) return;

			try {
				string jsonText = File.ReadAllText(sidecarPath);
				var obj = Newtonsoft.Json.Linq.JObject.Parse(jsonText);
				int version = (int?)obj["version"] ?? 0;
				if (version != 1) {
					Console.WriteLine($"[RoomEmission] Ignoring {sidecarPath}: unsupported version {version} (want 1)");
					return;
				}
				var textures = obj["textures"] as Newtonsoft.Json.Linq.JObject;
				if (textures != null) {
					foreach (var prop in textures.Properties()) {
						var item = prop.Value as Newtonsoft.Json.Linq.JObject;
						if (item == null) continue;
						m_roomEmissionKnown.Add(prop.Name);
						if ((bool?)item["admitted"] ?? false) {
							float scale = (float?)item["emission_scale"] ?? 0.0f;
							m_roomEmission[prop.Name] = Math.Max(0.0f, Math.Min(1.0f, scale));
						}
					}
				}
				var variants = obj["variants"] as Newtonsoft.Json.Linq.JObject;
				if (variants != null) {
					foreach (var prop in variants.Properties()) {
						var item = prop.Value as Newtonsoft.Json.Linq.JObject;
						if (item == null) continue;
						float scale = (float?)item["emission_scale"] ?? 0.0f;
						m_roomEmissionVariants[prop.Name] = Math.Max(0.0f, Math.Min(1.0f, scale));
					}
				}
				Console.WriteLine($"[RoomEmission] Loaded {m_roomEmission.Count} admitted textures, {m_roomEmissionVariants.Count} dim variants from {sidecarPath}");
			} catch (Exception ex) {
				Console.WriteLine($"[RoomEmission ERROR] Failed to load {sidecarPath}: {ex.Message}");
			}
		}

		// FIX-03: emission scale for a material name (matName, falling
		// back to lowerName, mirroring the metadata lookup): dim variant
		// -> its per-room scale; admitted texture -> its level scale;
		// measured-but-not-admitted texture -> 0 (no emission, matching
		// the fit's zero subtraction); unmeasured texture -> 1.0 (flat
		// pre-FIX-03 behaviour).
		private float GetEmissionScale(string matName, string lowerName)
		{
			if (m_roomEmission == null) EnsureRoomEmissionLoaded();
			if (m_roomEmissionVariants != null) {
				if (m_roomEmissionVariants.TryGetValue(matName, out float vs)) return vs;
				if (m_roomEmissionVariants.TryGetValue(lowerName, out vs)) return vs;
			}
			if (m_roomEmission != null) {
				if (m_roomEmission.TryGetValue(matName, out float s)) return s;
				if (m_roomEmission.TryGetValue(lowerName, out s)) return s;
			}
			if (m_roomEmissionKnown != null) {
				if (m_roomEmissionKnown.Contains(matName)) return 0.0f;
				if (m_roomEmissionKnown.Contains(lowerName)) return 0.0f;
			}
			return 1.0f;
		}

		// FIX-03 (gate fix, Dec 4): true iff the sidecar admits this material
		// -- an admitted base texture or a per-room dim variant. Measured-but-
		// not-admitted textures are NOT in these tables (they get scale 0 from
		// GetEmissionScale), so they are never admitted here. Unmeasured
		// textures return false, leaving the gate exactly as before.
		private bool RoomEmissionAdmits(string matName, string lowerName)
		{
			if (m_roomEmission == null) EnsureRoomEmissionLoaded();
			if (m_roomEmissionVariants != null) {
				if (m_roomEmissionVariants.ContainsKey(matName)) return true;
				if (m_roomEmissionVariants.ContainsKey(lowerName)) return true;
			}
			if (m_roomEmission != null) {
				if (m_roomEmission.ContainsKey(matName)) return true;
				if (m_roomEmission.ContainsKey(lowerName)) return true;
			}
			return false;
		}

		private void EnsureTextureMetadataLoaded()
		{
			if (m_textureMetadata != null) return;
			m_textureMetadata = new Dictionary<string, TextureMetadataEntry>(StringComparer.OrdinalIgnoreCase);

			if (string.IsNullOrEmpty(CustomTexturesDir)) return;

			string metaPath = Path.Combine(CustomTexturesDir, "texture_metadata.json");
			if (!File.Exists(metaPath)) return;

			try {
				string jsonText = File.ReadAllText(metaPath);
				var obj = Newtonsoft.Json.Linq.JObject.Parse(jsonText);
				foreach (var prop in obj.Properties()) {
					var item = prop.Value as Newtonsoft.Json.Linq.JObject;
					if (item == null) continue;
					var meta = new TextureMetadataEntry();
					meta.is_metal = (bool?)item["is_metal"] ?? false;
					meta.is_marble = (bool?)item["is_marble"] ?? false;
					meta.is_light = (bool?)item["is_light"] ?? false;
					meta.is_glass = (bool?)item["is_glass"] ?? false;
					meta.is_sky = (bool?)item["is_sky"] ?? false;
					meta.is_sky_dome = (bool?)item["is_sky_dome"] ?? false;
					meta.stockMaterial = (string)item["stockMaterial"];
					var colArr = item["color"] as Newtonsoft.Json.Linq.JArray;
					if (colArr != null && colArr.Count >= 3) {
						meta.color = new float[] {
							(float)colArr[0],
							(float)colArr[1],
							(float)colArr[2]
						};
					}
					m_textureMetadata[prop.Name] = meta;
				}
				Console.WriteLine($"[TextureMeta] Loaded {m_textureMetadata.Count} texture metadata entries from {metaPath}");
			} catch (Exception ex) {
				Console.WriteLine($"[TextureMeta ERROR] Failed to load {metaPath}: {ex.Message}");
			}
		}

		public SceneBroker(OverloadLevelConvertSerializer serializer, LevelType levelType)
		{
			this.LevelExportType = levelType;
			Serializers.RegisterSerializers();

			System.Diagnostics.Debug.Assert(serializer.IsWriting);
			m_serializer = serializer;

			m_assetMaterials.Clear();
			m_customMaterialLookupNameToGuid.Clear();
			m_customToStockEmissiveMap.Clear();
			m_customToStockOpaqueMap.Clear();
			m_usedStockMaterials.Clear();
			m_metallicGlossTexGuids.Clear();
			m_flatNormalTexGuid = Guid.Empty;
			m_blackTexGuid = Guid.Empty;
			m_whiteTexGuid = Guid.Empty;
			m_textureMetadata = null;
		}

		public LevelType LevelExportType
		{
			get;
			private set;
		}

		[DllImport("EditorPhysics.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		public static extern int editor_physics_initialize();

		[DllImport("EditorPhysics.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		public static extern void editor_physics_shutdown();

		[DllImport("EditorPhysics.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		public static extern void editor_deregister_all_trianglemeshes();

		[DllImport("EditorPhysics.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		public static extern void editor_deregister_trianglemesh(UInt32 id);

		[DllImport("EditorPhysics.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		public static extern UInt32 editor_register_trianglemesh(UInt32 numVerts, [In] float[] verts, UInt32 numTris, [In] UInt32[] indices, UInt32 layerMask);

		[DllImport("EditorPhysics.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
		public static extern int editor_do_linecast(float ox, float oy, float oz, float dx, float dy, float dz, float max_dist, UInt32 layerMask);

		public class PhysicsScene : IDisposable
		{
			public PhysicsScene(UnityEngine.Vector3 _worldMin, UnityEngine.Vector3 _worldMax)
			{
				editor_physics_initialize();
			}

			~PhysicsScene()
			{
				Dispose(false);
			}

			bool m_disposed = false;
			protected virtual void Dispose(bool disposing)
			{
				if (m_disposed)
					return;

				if (disposing) {
					// Free any managed objects here.
					//
				}

				// Free any unmanaged objects here.
				//
				editor_physics_shutdown();
				m_disposed = true;
			}

			public void Dispose()
			{
				// Dispose of unmanaged resources.
				Dispose(true);

				// Suppress finalization.
				GC.SuppressFinalize(this);
			}

			public void AddCollisionMesh(UnityEngine.Mesh mesh, int layer)
			{
				int meshNumSubmeshes = mesh.subMeshCount;
				List<uint> meshIndices = new List<uint>();
				for (int i = 0; i < meshNumSubmeshes; ++i) {
					meshIndices.AddRange(mesh.GetTriangles(i).Select(id => (uint)id));
				}
				uint[] indices = meshIndices.ToArray();

				var meshVerts = mesh.vertices;
				float[] verts = new float[meshVerts.Length * 3];
				for (int i = 0; i < meshVerts.Length; ++i) {
					var v = meshVerts[i];
					int baseI = i * 3;
					verts[baseI + 0] = v.x;
					verts[baseI + 1] = v.y;
					verts[baseI + 2] = v.z;
				}

				uint layerMask = 1U << layer;
				editor_register_trianglemesh((uint)meshVerts.Length, verts, (uint)indices.Length / 3, indices, layerMask);
			}

			public uint AddMultiCollisionMesh(int layer, UnityEngine.Mesh[] meshes)
			{
				int numMeshes = meshes.Length;

				List<float> allMeshVerts = new List<float>();
				List<uint> meshIndices = new List<uint>();
				uint meshVertOffset = 0;
				for (int i = 0; i < numMeshes; ++i) {
					meshVertOffset = (uint)allMeshVerts.Count / 3;
					allMeshVerts.AddRange(meshes[i].vertices.SelectMany(v => new float[] { v.x, v.y, v.z }));

					int smCount = meshes[i].subMeshCount;
					for (int sm = 0; sm < smCount; ++sm) {
						int[] tris = meshes[i].GetTriangles(sm);
						meshIndices.AddRange(tris.Select(idx => (uint)idx + meshVertOffset));
					}
				}

				uint layerMask = 1U << layer;
				return editor_register_trianglemesh((uint)allMeshVerts.Count / 3, allMeshVerts.ToArray(), (uint)meshIndices.Count / 3, meshIndices.ToArray(), layerMask);
			}

			public bool Linecast(UnityEngine.Vector3 p1, UnityEngine.Vector3 p2, int layerMask)
			{
				var dir = p2 - p1;
				float dirLen = dir.magnitude;
				dir.Normalize();
				bool hasHit = OverloadLevelExport.SceneBroker.editor_do_linecast(p1.x, p1.y, p1.z, dir.x, dir.y, dir.z, dirLen, (UInt32)layerMask) != 0;
				return hasHit;
			}
		}

		public PhysicsScene GetPhysicsScene()
		{
			if (m_physics == null) {
				m_physics = GeneratePhysicsScene();
			}
			return m_physics;
		}

		public void MarkPhysicsSceneDirty()
		{
			if (m_physics != null) {
				m_physics.Dispose();
				m_physics = null;
			}
		}

		PhysicsScene GeneratePhysicsScene()
		{
			Action<IGameObjectBroker> processChildHierarchy = null;

			List<Tuple<int, UnityEngine.Mesh>> collisionList = new List<Tuple<int, UnityEngine.Mesh>>();
			UnityEngine.Vector3 worldMinAABB = new UnityEngine.Vector3(System.Single.MaxValue, System.Single.MaxValue, System.Single.MaxValue);
			UnityEngine.Vector3 worldMaxAABB = new UnityEngine.Vector3(-worldMinAABB.x, -worldMinAABB.y, -worldMinAABB.z);

			processChildHierarchy = (go) => {
				// Look for a mesh collider
				var meshColliderComponent = go.GetComponentOnlyValidInExport("MeshCollider");
				if (meshColliderComponent != null) {
					// There is a mesh collider on this object
					bool isTrigger;
					if (!meshColliderComponent.TryGetPropertyDuringExport<bool>("isTrigger", out isTrigger) || isTrigger == false) {
						// Not a trigger, get the mesh
						UnityEngine.Mesh mesh;
						if (meshColliderComponent.TryGetPropertyDuringExport<UnityEngine.Mesh>("sharedMesh", out mesh) &&
							mesh.vertices.Length != 0) {
							collisionList.Add(new Tuple<int, UnityEngine.Mesh>(go.Layer, mesh));
							var meshMin = mesh.bounds.min;
							var meshMax = mesh.bounds.max;
							worldMinAABB = UnityEngine.Vector3.Min(worldMinAABB, meshMin);
							worldMaxAABB = UnityEngine.Vector3.Max(worldMaxAABB, meshMax);
						};
					}
				}

				// Dive into the children
				var transform = go.Transform;
				int numChildren = transform.ChildCount;
				for (int child = 0; child < numChildren; ++child) {
					var childTransform = transform.GetChild(child);
					var childGo = childTransform.ownerGameObject;
					processChildHierarchy(childGo);
				}
			};
			
			// Collect all of the collision meshes
			var rootLevelGOs = GetRootGameObjects();
			foreach (var go in rootLevelGOs) {
				processChildHierarchy(go);
			}

			PhysicsScene scene = new PhysicsScene(worldMinAABB, worldMaxAABB);

			//var bodies = collisionList.GroupBy(x => x.Item1)
			//	.Select(group => {
			//		return scene.AddMultiCollisionMesh(group.Key, group.Select(x => x.Item2).ToArray());
			//	})
			//	.ToArray();

			foreach (var datum in collisionList) {
				scene.AddCollisionMesh(datum.Item2, datum.Item1);
			}

			return scene;
		}

		Guid GetComponentParentGameObject(Guid componentUID)
		{
			Guid uid;
			if (!m_componentToParentGameObject.TryGetValue(componentUID, out uid)) {
				return Guid.Empty;
			}
			return uid;
		}

		Guid[] LookupGameObjectComponentsByType(Guid gameObjectUID, string typeName)
		{
			Dictionary<string, List<Guid>> componentMap;
			if (!m_gameObjectUniverseWithComponents.TryGetValue(gameObjectUID, out componentMap)) {
				return null;
			}

			List<Guid> guids;
			if (!componentMap.TryGetValue(typeName, out guids)) {
				return new Guid[0];
			}

			return guids.ToArray();
		}

		enum CreateGameObjectSerializeMode
		{
			NoCommand,
			CreateNewGameObject,
			CreateInlinePrefab,
		}

		Guid CreateNewGameObject(CreateGameObjectSerializeMode mode, Guid uidToUse)
		{
			if (mode != CreateGameObjectSerializeMode.CreateInlinePrefab) {
				MarkPhysicsSceneDirty();
			}

			Guid uid = uidToUse;
			Guid transform = Guid.NewGuid();
			if (uid == Guid.Empty) {
				uid = Guid.NewGuid();
			}

			List<Guid> components = new List<Guid>();
			components.Add(transform);
			Dictionary<string, List<Guid>> componentMap = new Dictionary<string, List<Guid>>();
			componentMap.Add("Transform", components);
			var transformProps = new Dictionary<string, object>();

			transformProps["position"] = new UnityEngine.Vector3(0.0f, 0.0f, 0.0f);
			transformProps["rotation"] = new UnityEngine.Quaternion(0.0f, 0.0f, 0.0f, 1.0f);

			m_gameObjectUniverseWithComponents.Add(uid, componentMap);
			m_gameObjectProperties.Add(uid, new Dictionary<string, object>());
			m_componentToParentGameObject.Add(transform, uid);
			m_componentProperties.Add(transform, transformProps);
			m_componentToType.Add(transform, "Transform");
			m_childLinksByParentTransformComponent.Add(transform, new List<Guid>());

			if (mode == CreateGameObjectSerializeMode.CreateNewGameObject) {
				var cmd = new CmdCreateNewGameObject();
				cmd.gameObjectGuid = uid;
				cmd.transformGuid = transform;
				cmd.Serialize(m_serializer);
			} else if (mode == CreateGameObjectSerializeMode.CreateInlinePrefab) {
				var cmd = new CmdCreateInlinePrefab();
				cmd.prefabGuid = uid;
				cmd.transformGuid = transform;
				cmd.Serialize(m_serializer);
			}

			return uid;
		}

		Guid CreateComponentOnGameObject(Guid gameObjectUID, string typeName)
		{
			MarkPhysicsSceneDirty();

			Dictionary<string, List<Guid>> componentMap;
			if (!m_gameObjectUniverseWithComponents.TryGetValue(gameObjectUID, out componentMap)) {
				throw new Exception("GameObject is invalid");
			}

			List<Guid> guids;
			if (!componentMap.TryGetValue(typeName, out guids)) {
				guids = new List<Guid>();
				componentMap.Add(typeName, guids);
			}

			Guid uid = Guid.NewGuid();
			guids.Add(uid);

			m_componentToParentGameObject.Add(uid, gameObjectUID);
			m_componentProperties.Add(uid, new Dictionary<string, object>());
			m_componentToType.Add(uid, typeName);

			var cmd = new CmdGameObjectAddComponent();
			cmd.thisGameObjectGuid = gameObjectUID;
			cmd.newComponentGuid = uid;
			cmd.componentTypeName = typeName;
			cmd.Serialize(m_serializer);

			return uid;
		}

		private void EnsureHelperTexturesCreated()
		{
			if (m_flatNormalTexGuid == Guid.Empty) {
				m_flatNormalTexGuid = Guid.NewGuid();
				var flatNormTex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.ARGB32, false);
				flatNormTex.filterMode = UnityEngine.FilterMode.Point;
				flatNormTex.name = "__d3_flat_normal";
				// RGBA(128, 128, 255, 128) unpacks to (0, 0, 1) in both standard RGB normal unpacking AND Unity DXT5nm (wy * 2 - 1) unpacking
				var normPixels = new UnityEngine.Color32[4];
				for (int i = 0; i < 4; i++) {
					normPixels[i] = new UnityEngine.Color32(128, 128, 255, 128);
				}
				flatNormTex.SetPixels32(normPixels);
				new CmdCreateTexture2D(m_flatNormalTexGuid, flatNormTex).Serialize(m_serializer);
			}

			if (m_blackTexGuid == Guid.Empty) {
				m_blackTexGuid = Guid.NewGuid();
				var blackTex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.ARGB32, false);
				blackTex.filterMode = UnityEngine.FilterMode.Point;
				blackTex.name = "__d3_black_clear";
				var blackPixels = new UnityEngine.Color32[4];
				for (int i = 0; i < 4; i++) {
					blackPixels[i] = new UnityEngine.Color32(0, 0, 0, 0);
				}
				blackTex.SetPixels32(blackPixels);
				new CmdCreateTexture2D(m_blackTexGuid, blackTex).Serialize(m_serializer);
			}

			if (m_whiteTexGuid == Guid.Empty) {
				m_whiteTexGuid = Guid.NewGuid();
				var whiteTex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.ARGB32, false);
				whiteTex.filterMode = UnityEngine.FilterMode.Point;
				whiteTex.name = "__d3_white_occ";
				var whitePixels = new UnityEngine.Color32[4];
				for (int i = 0; i < 4; i++) {
					whitePixels[i] = new UnityEngine.Color32(255, 255, 255, 255);
				}
				whiteTex.SetPixels32(whitePixels);
				new CmdCreateTexture2D(m_whiteTexGuid, whiteTex).Serialize(m_serializer);
			}
		}

		private Guid GetOrCreateMetallicGlossTex(float metallic, float glossiness)
		{
			byte mByte = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(metallic * 255.0f)));
			byte gByte = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(glossiness * 255.0f)));
			int key = (mByte << 8) | gByte;
			Guid texGuid;
			if (!m_metallicGlossTexGuids.TryGetValue(key, out texGuid)) {
				texGuid = Guid.NewGuid();
				var mgTex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.ARGB32, false);
				mgTex.filterMode = UnityEngine.FilterMode.Point;
				mgTex.name = $"__d3_mg_{mByte}_{gByte}";
				// Unity Standard _MetallicGlossMap reads R for Metallic and A for Smoothness
				var mgPixels = new UnityEngine.Color32[4];
				for (int i = 0; i < 4; i++) {
					mgPixels[i] = new UnityEngine.Color32(mByte, mByte, mByte, gByte);
				}
				mgTex.SetPixels32(mgPixels);
				new CmdCreateTexture2D(texGuid, mgTex).Serialize(m_serializer);
				m_metallicGlossTexGuids[key] = texGuid;
			}
			return texGuid;
		}

		private string AllocateStockMaterial(string matName, bool isEmissive)
		{
			string stockMatName;
			if (isEmissive) {
				if (m_customToStockEmissiveMap.TryGetValue(matName, out stockMatName)) {
					return stockMatName;
				}
				for (int i = 0; i < s_stockEmissiveMaterials.Length; i++) {
					string candidate = s_stockEmissiveMaterials[i];
					if (!m_usedStockMaterials.Contains(candidate)) {
						m_usedStockMaterials.Add(candidate);
						m_customToStockEmissiveMap[matName] = candidate;
						if (m_customToStockEmissiveMap.Count >= (int)(s_stockEmissiveMaterials.Length * 0.85)) {
							Console.WriteLine($"[Texture WARNING] Emissive pool usage high: {m_customToStockEmissiveMap.Count}/{s_stockEmissiveMaterials.Length} slots used (latest: {matName} -> {candidate})");
						}
						return candidate;
					}
				}
				Console.WriteLine($"[Texture POOL EXHAUSTION WARNING] All {s_stockEmissiveMaterials.Length} emissive slots used! Allocating unused _EMISSION-capable fallback from s_stockOpaqueMaterials for '{matName}'!");
				// Indices 86..283 of s_stockOpaqueMaterials have _EMISSION compiled in their m_ShaderKeywords
				for (int i = s_stockOpaqueMaterials.Length - 1; i >= 0; i--) {
					string candidate = s_stockOpaqueMaterials[i];
					if (!m_usedStockMaterials.Contains(candidate)) {
						m_usedStockMaterials.Add(candidate);
						m_customToStockEmissiveMap[matName] = candidate;
						return candidate;
					}
				}
				stockMatName = s_stockEmissiveMaterials[m_customToStockEmissiveMap.Count % s_stockEmissiveMaterials.Length];
				m_customToStockEmissiveMap[matName] = stockMatName;
				return stockMatName;
			} else {
				if (m_customToStockOpaqueMap.TryGetValue(matName, out stockMatName)) {
					return stockMatName;
				}
				for (int i = 0; i < s_stockOpaqueMaterials.Length; i++) {
					string candidate = s_stockOpaqueMaterials[i];
					if (!m_usedStockMaterials.Contains(candidate)) {
						m_usedStockMaterials.Add(candidate);
						m_customToStockOpaqueMap[matName] = candidate;
						if (m_customToStockOpaqueMap.Count >= (int)(s_stockOpaqueMaterials.Length * 0.85)) {
							Console.WriteLine($"[Texture WARNING] Opaque pool usage high: {m_customToStockOpaqueMap.Count}/{s_stockOpaqueMaterials.Length} slots used (latest: {matName} -> {candidate})");
						}
						return candidate;
					}
				}
				Console.WriteLine($"[Texture POOL EXHAUSTION WARNING] All {s_stockOpaqueMaterials.Length} opaque slots used for '{matName}'!");
				stockMatName = s_stockOpaqueMaterials[m_customToStockOpaqueMap.Count % s_stockOpaqueMaterials.Length];
				m_customToStockOpaqueMap[matName] = stockMatName;
				return stockMatName;
			}
		}

		public Guid RegisterMaterialIfNeeded(UnityEngine.Material mat)
		{
			Guid guid;
			if (m_assetMaterials.TryGetValue(mat, out guid)) {
				return guid;
			}

			if (m_customMaterialLookupNameToGuid.TryGetValue(mat.m_materialLookupName, out guid)) {
				m_assetMaterials.Add(mat, guid);
				return guid;
			}

			guid = Guid.NewGuid();
			m_assetMaterials.Add(mat, guid);

			string matName = mat.m_materialLookupName;
			if (matName.Equals("bluesky", StringComparison.OrdinalIgnoreCase)) {
				m_customMaterialLookupNameToGuid[matName] = guid;
				var bundleGuid = Guid.NewGuid();
				new CmdLoadAssetBundle("bluesky", "bluesky", bundleGuid).Serialize(m_serializer);
				new CmdLoadAssetFromAssetBundle(bundleGuid, "Assets/bluesky.mat", guid).Serialize(m_serializer);
				Console.WriteLine($"[Sky] Bound material '{matName}' to asset bundle 'bluesky/windows/bluesky' (Assets/bluesky.mat)");
				return guid;
			}
			string customTexPath = null;
			if (!string.IsNullOrEmpty(CustomTexturesDir)) {
				string testPath = Path.Combine(CustomTexturesDir, matName + ".png");
				if (File.Exists(testPath)) {
					customTexPath = testPath;
				}
			}

			if (customTexPath != null) {
				m_customMaterialLookupNameToGuid[matName] = guid;

				string lowerName = matName.ToLowerInvariant();
				bool isGlass = false;

				EnsureTextureMetadataLoaded();
				EnsureRoomEmissionLoaded();
				EnsureHelperTexturesCreated();

				TextureMetadataEntry meta = null;
				if (m_textureMetadata != null) {
					if (!m_textureMetadata.TryGetValue(matName, out meta)) {
						m_textureMetadata.TryGetValue(lowerName, out meta);
					}
				}

				if (meta != null && meta.is_glass) {
					isGlass = true;
				} else if (meta == null) {
					if (lowerName.Contains("glass") || lowerName.Contains("window") || lowerName.Contains("pane")) {
						isGlass = true;
					}
				}

				bool isLiquid = lowerName.Contains("lava") || lowerName.Contains("water") || lowerName.Contains("slime") || lowerName.Contains("acid");
				bool isEmissiveLiquid = lowerName.Contains("lava") || lowerName.Contains("slime") || lowerName.Contains("acid");

				// Determine if texture is an emissive fixture BEFORE selecting the stock material shader
				bool isLightFixture = false;
				float emissR = 1.0f, emissG = 1.0f, emissB = 1.0f;
				float d3LightMax = 0.0f; // Nov 19: D3 table.gam light-colour max (absolute units) — see glowing-surface gate below
				bool colorFromMeta = false;

				if (meta != null && meta.is_light) {
					isLightFixture = true;
					if (meta.color != null && (meta.color[0] > 0 || meta.color[1] > 0 || meta.color[2] > 0)) {
						float maxChan = Math.Max(meta.color[0], Math.Max(meta.color[1], meta.color[2]));
						d3LightMax = maxChan;
						if (maxChan > 0.001f) {
							emissR = meta.color[0] / maxChan;
							emissG = meta.color[1] / maxChan;
							emissB = meta.color[2] / maxChan;
							float colorDiff = Math.Max(Math.Abs(meta.color[0] - meta.color[1]), Math.Max(Math.Abs(meta.color[1] - meta.color[2]), Math.Abs(meta.color[0] - meta.color[2])));
							if (colorDiff > 0.05f * maxChan) {
								colorFromMeta = true;
							}
						}
					}
				}
				if (!isLightFixture && meta == null) {
					// Fallback only when no texture_metadata.json entry exists: require unequivocal light/sign keywords
					string[] lightKeywords = new string[] {
						"light", "lite", "lamp", "fluoro", "neon", "glow",
						"sign", "sighn", "deck", "monitor", "screen", "lwpiltop", "piltop", "normlight", "energy"
					};
					string[] nonLightKeywords = new string[] {
						"lightmap", "lightgrey", "delight", "flight", "slight", "lightning",
						"window", "wind", "cinder", "grind", "blind", "find", "bind", "kind", "mind", "behind",
						"purpledoor", "purplemetal"
					};
					if (lightKeywords.Any(kw => lowerName.Contains(kw)) && !nonLightKeywords.Any(kw => lowerName.Contains(kw))) {
						isLightFixture = true;
					}
				}

				// Sky (D3 TSKY): a sky texture is self-illuminating by definition -- it
				// bypasses the glowing-surface gate below and is allocated from the
				// emissive stock pool. is_sky_dome is the dome texture only (opaque);
				// satellite/star discs are alpha-blended (Fade mode).
				bool isSky = (meta != null && meta.is_sky);
				bool isSkyDome = (meta != null && meta.is_sky_dome);
				
				string stockMatName;
				string overrideMat = (meta != null) ? meta.stockMaterial : null;
				if (!string.IsNullOrEmpty(overrideMat)) {
					// Per-texture stock-material override (texture_metadata.json "stockMaterial"): an explicit naming wins over positional allocation, so a texture can target its own stock material (e.g. pillar -> om_pillar_01a) instead of taking whatever pool slot comes up first. The name must exist in a stock pool; an unknown name falls back to positional allocation with a loud warning rather than registering a material the game cannot resolve.
					string canonical = null;
					foreach (string cand in s_stockOpaqueMaterials) {
						if (cand.Equals(overrideMat, StringComparison.OrdinalIgnoreCase)) { canonical = cand; break; }
					}
					if (canonical == null) {
						foreach (string cand in s_stockEmissiveMaterials) {
							if (cand.Equals(overrideMat, StringComparison.OrdinalIgnoreCase)) { canonical = cand; break; }
						}
					}
					if (canonical != null) {
						stockMatName = canonical;
						if (!m_usedStockMaterials.Add(stockMatName)) {
							Console.WriteLine($"[Texture WARNING] stockMaterial override '{stockMatName}' for '{matName}' is already used by another texture -- sharing the stock material (explicit override wins)");
						}
						if (isLightFixture || isEmissiveLiquid || isSky) {
							m_customToStockEmissiveMap[matName] = stockMatName;
						} else {
							m_customToStockOpaqueMap[matName] = stockMatName;
						}
						Console.WriteLine($"[Texture] stockMaterial override: {matName} -> {stockMatName}");
					} else {
						Console.WriteLine($"[Texture WARNING] stockMaterial override '{overrideMat}' for '{matName}' is not a known stock material -- falling back to positional allocation");
						stockMatName = isGlass ? "transparent1" : AllocateStockMaterial(matName, isLightFixture || isEmissiveLiquid || isSky);
					}
				} else if (isGlass) {
					stockMatName = "transparent1";
				} else {
					stockMatName = AllocateStockMaterial(matName, isLightFixture || isEmissiveLiquid || isSky);
				}

				var regCmd = new CmdAssetRegisterMaterial();
				regCmd.materialAssetGuid = guid;
				regCmd.geometryType = (int)mat.m_geomType;
				regCmd.materialLookupName = stockMatName;
				regCmd.Serialize(m_serializer);

				try {
					using (var bmp = new System.Drawing.Bitmap(customTexPath)) {
						int w = bmp.Width;
						int h = bmp.Height;
						var lockData = bmp.LockBits(
							new System.Drawing.Rectangle(0, 0, w, h),
							System.Drawing.Imaging.ImageLockMode.ReadOnly,
							System.Drawing.Imaging.PixelFormat.Format32bppArgb);

						int srcStride = lockData.Stride;
						byte[] srcBytes = new byte[Math.Abs(srcStride) * h];
						System.Runtime.InteropServices.Marshal.Copy(lockData.Scan0, srcBytes, 0, srcBytes.Length);
						bmp.UnlockBits(lockData);

						var pixels = new UnityEngine.Color32[w * h];
						for (int y = 0; y < h; y++) {
							int srcY = (h - 1 - y); // bottom-to-top
							int srcRowStart = srcY * Math.Abs(srcStride);
							int dstRowStart = y * w;
							for (int x = 0; x < w; x++) {
								int srcOffset = srcRowStart + x * 4;
								byte b = srcBytes[srcOffset + 0];
								byte g = srcBytes[srcOffset + 1];
								byte r = srcBytes[srcOffset + 2];
								byte a = srcBytes[srcOffset + 3];
								pixels[dstRowStart + x] = new UnityEngine.Color32(r, g, b, a);
							}
						}

						Guid texGuid = Guid.NewGuid();
						var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.ARGB32, false);
						tex.filterMode = (w <= 64) ? UnityEngine.FilterMode.Point : UnityEngine.FilterMode.Bilinear;
						tex.name = matName;
						tex.SetPixels32(pixels);

						var texCmd = new CmdCreateTexture2D(texGuid, tex);
						texCmd.Serialize(m_serializer);

						var setTexCmd = new CmdMaterialSetTexture(guid, "_MainTex", texGuid);
						setTexCmd.Serialize(m_serializer);

						// Explicitly reset UV tiling scale=(1,1) and offset=(0,0) on _MainTex and _EmissionMap
						new CmdMaterialSetVector(guid, "_MainTex_ST", new UnityEngine.Vector4(1.0f, 1.0f, 0.0f, 0.0f)).Serialize(m_serializer);
						new CmdMaterialSetVector(guid, "_EmissionMap_ST", new UnityEngine.Vector4(1.0f, 1.0f, 0.0f, 0.0f)).Serialize(m_serializer);
						new CmdMaterialSetVector(guid, "_DetailAlbedoMap_ST", new UnityEngine.Vector4(1.0f, 1.0f, 0.0f, 0.0f)).Serialize(m_serializer);
						new CmdMaterialSetTextureScale(guid, "_MainTex", new UnityEngine.Vector2(1.0f, 1.0f)).Serialize(m_serializer);
						new CmdMaterialSetTextureScale(guid, "_EmissionMap", new UnityEngine.Vector2(1.0f, 1.0f)).Serialize(m_serializer);

						var setColorCmd = new CmdMaterialSetColor(guid, "_Color", new UnityEngine.Color(1.0f, 1.0f, 1.0f, 1.0f));
						setColorCmd.Serialize(m_serializer);

						float metallic = 0.0f;
						float glossiness = 0.20f;

						if (meta != null) {
							if (meta.is_metal) {
								metallic = 0.28f;
								glossiness = 0.40f;
							} else if (meta.is_marble) {
								metallic = 0.05f;
								glossiness = 0.45f;
							}
						} else {
							// Fallback: check name keywords if no metadata entry
							if (lowerName.Contains("metal") || lowerName.Contains("iron") || lowerName.Contains("steel") || lowerName.Contains("pipe")) {
								metallic = 0.28f;
								glossiness = 0.40f;
							} else if (lowerName.Contains("marble")) {
								metallic = 0.05f;
								glossiness = 0.45f;
							}
						}

						// Evict all stock secondary maps by binding real 2x2 replacement textures AND zeroing bump/occlusion/parallax scales.
						// This guarantees zero normal/metallic/detail bleed-through even when Unity's stripped shader variant keeps _NORMALMAP or _METALLICGLOSSMAP active.
						Guid mgTexGuid = GetOrCreateMetallicGlossTex(metallic, glossiness);
						new CmdMaterialSetTexture(guid, "_BumpMap", m_flatNormalTexGuid).Serialize(m_serializer);
						new CmdMaterialSetFloat(guid, "_BumpScale", 0.0f).Serialize(m_serializer);
						new CmdMaterialDisableKeyword(guid, "_NORMALMAP").Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_MetallicGlossMap", mgTexGuid).Serialize(m_serializer);
						new CmdMaterialDisableKeyword(guid, "_METALLICGLOSSMAP").Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_SpecGlossMap", m_blackTexGuid).Serialize(m_serializer);
						new CmdMaterialDisableKeyword(guid, "_SPECGLOSSMAP").Serialize(m_serializer);
						new CmdMaterialSetFloat(guid, "_GlossMapScale", glossiness).Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_OcclusionMap", m_whiteTexGuid).Serialize(m_serializer);
						new CmdMaterialSetFloat(guid, "_OcclusionStrength", 0.0f).Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_DetailAlbedoMap", m_blackTexGuid).Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_DetailMask", m_blackTexGuid).Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_DetailNormalMap", m_flatNormalTexGuid).Serialize(m_serializer);
						new CmdMaterialSetFloat(guid, "_DetailNormalMapScale", 0.0f).Serialize(m_serializer);
						new CmdMaterialDisableKeyword(guid, "_DETAIL_MULX2").Serialize(m_serializer);
						new CmdMaterialSetTexture(guid, "_ParallaxMap", m_blackTexGuid).Serialize(m_serializer);
						new CmdMaterialSetFloat(guid, "_Parallax", 0.0f).Serialize(m_serializer);
						new CmdMaterialDisableKeyword(guid, "_PARALLAXMAP").Serialize(m_serializer);

						var setSmoothCmd = new CmdMaterialSetFloat(guid, "_Glossiness", glossiness);
						setSmoothCmd.Serialize(m_serializer);

						var setMetallicCmd = new CmdMaterialSetFloat(guid, "_Metallic", metallic);
						setMetallicCmd.Serialize(m_serializer);

						if (isGlass) {
							new CmdMaterialSetColor(guid, "_TintColor", new UnityEngine.Color(0.07f, 0.085f, 0.11f, 0.25f)).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_ColorStrength", 1.0f).Serialize(m_serializer);
							new CmdMaterialSetColor(guid, "_Color", new UnityEngine.Color(1.0f, 1.0f, 1.0f, 1.0f)).Serialize(m_serializer);
							new CmdMaterialSetColor(guid, "_EmissionColor", UnityEngine.Color.black).Serialize(m_serializer);
							new CmdMaterialDisableKeyword(guid, "_EMISSION").Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_Glossiness", 0.70f).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_Metallic", 0.05f).Serialize(m_serializer);
							Console.WriteLine($"[Texture] Transparent glass configured (cloned transparent1, non-glowing tint (0.07, 0.085, 0.11, 0.25)): {matName}");
						}

						if (isLiquid) {
							float scrollU = 0.04f;
							float scrollV = 0.10f;
							if (lowerName.Contains("water")) {
								scrollU = 0.06f;
								scrollV = 0.08f;
							}

							new CmdMaterialSetFloat(guid, "_ScrollSpeedU", scrollU).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_ScrollSpeedV", scrollV).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_ScrollSpeed", scrollV).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_scroll_speed", scrollV).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_uv_slide_speed", scrollV).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_Speed", scrollV).Serialize(m_serializer);
							new CmdMaterialSetFloat(guid, "_AnimSpeed", scrollV).Serialize(m_serializer);
							new CmdMaterialSetVector(guid, "_MainTex_ST", new UnityEngine.Vector4(1.0f, 1.0f, scrollU, scrollV)).Serialize(m_serializer);

							if (lowerName.Contains("lava")) {
								new CmdMaterialSetFloat(guid, "_Glossiness", 0.35f).Serialize(m_serializer);
								new CmdMaterialSetFloat(guid, "_Metallic", 0.0f).Serialize(m_serializer);
								new CmdMaterialSetTexture(guid, "_EmissionMap", texGuid).Serialize(m_serializer);
								new CmdMaterialSetColor(guid, "_EmissionColor", new UnityEngine.Color(0.85f, 0.35f, 0.08f, 1.0f)).Serialize(m_serializer);
								new CmdMaterialEnableKeyword(guid, "_EMISSION").Serialize(m_serializer);
								Console.WriteLine($"[Texture] Animated flowing lava configured: {matName} -> {stockMatName} (scroll: {scrollU:F2}, {scrollV:F2})");
							} else if (lowerName.Contains("water")) {
								new CmdMaterialSetFloat(guid, "_Glossiness", 0.85f).Serialize(m_serializer);
								new CmdMaterialSetFloat(guid, "_Metallic", 0.05f).Serialize(m_serializer);
								Console.WriteLine($"[Texture] Animated flowing water configured: {matName} -> {stockMatName} (scroll: {scrollU:F2}, {scrollV:F2})");
							} else if (lowerName.Contains("slime") || lowerName.Contains("acid")) {
								new CmdMaterialSetFloat(guid, "_Glossiness", 0.75f).Serialize(m_serializer);
								new CmdMaterialSetFloat(guid, "_Metallic", 0.05f).Serialize(m_serializer);
								new CmdMaterialSetTexture(guid, "_EmissionMap", texGuid).Serialize(m_serializer);
								new CmdMaterialSetColor(guid, "_EmissionColor", new UnityEngine.Color(0.25f, 0.40f, 0.30f, 1.0f)).Serialize(m_serializer);
								new CmdMaterialEnableKeyword(guid, "_EMISSION").Serialize(m_serializer);
								Console.WriteLine($"[Texture] Animated flowing acid/slime configured: {matName} -> {stockMatName} (scroll: {scrollU:F2}, {scrollV:F2})");
							}
						}

						if (isSky) {
							// Sky (D3 TSKY dome / satellites / stars): self-illuminating by
							// definition -- bypasses the glowing-surface gate entirely. The
							// texture renders at full brightness via _EmissionMap = own texture
							// and a full-strength _EmissionColor (the dome's is white since its
							// table.gam colour is black; satellites/stars use their TSKY tint =
							// the metadata colour, normalised to max 1.0 above). This is the
							// unlit effect: the .sp stream has no per-material shader override,
							// so full-strength emission is how a sky is made unlit.
							// RenderSettings.fog is off in every measured level (and a GameMod
							// guard forces it off when a D3 sky is present), so the sky is
							// fog-immune in practice.
							new CmdMaterialSetTexture(guid, "_EmissionMap", texGuid).Serialize(m_serializer);
							new CmdMaterialSetColor(guid, "_EmissionColor", new UnityEngine.Color(emissR, emissG, emissB, 1.0f)).Serialize(m_serializer);
							new CmdMaterialEnableKeyword(guid, "_EMISSION").Serialize(m_serializer);
							new CmdMaterialSetColor(guid, "_Color", UnityEngine.Color.black).Serialize(m_serializer);
							if (!isSkyDome) {
								// Satellite / star discs: alpha-blended (Fade mode) so the
								// texture's transparent edges soften instead of cutting hard.
								// The dome stays opaque. Straight alpha (the converter writes
								// straight-alpha ARGB32), so Fade (SrcAlpha / OneMinusSrcAlpha)
								// is the correct mode; renderQueue is not settable from the .sp
								// stream, so the discs stay in the opaque queue -- correct for
								// a sky (depth-tested against the terrain, nothing behind them).
								new CmdMaterialSetFloat(guid, "_Mode", 2.0f).Serialize(m_serializer);
								new CmdMaterialSetFloat(guid, "_SrcBlend", 5.0f).Serialize(m_serializer);
								new CmdMaterialSetFloat(guid, "_DstBlend", 6.0f).Serialize(m_serializer);
								new CmdMaterialSetFloat(guid, "_ZWrite", 0.0f).Serialize(m_serializer);
								new CmdMaterialEnableKeyword(guid, "_ALPHABLEND_ON").Serialize(m_serializer);
								}
								string skyKind = isSkyDome ? "dome, opaque" : "disc, Fade";
								Console.WriteLine($"[Texture] Sky material (is_sky, {skyKind}): {matName} -> {stockMatName} (emission {emissR:F2}, {emissG:F2}, {emissB:F2})");
								} else if (isLightFixture) {
							// The texture's own bright texels are measured for every fixture (not only
							// when no D3 colour exists): they are the glowing-surface gate below, and
							// the hue source when D3 supplies no colour.
							long rSum = 0, gSum = 0, bSum = 0, brightPixelCount = 0;
							for (int pIdx = 0; pIdx < pixels.Length; pIdx++) {
								var p = pixels[pIdx];
								int lum = (int)(0.299f * p.r + 0.587f * p.g + 0.114f * p.b);
								if (lum > 140) {
									rSum += p.r;
									gSum += p.g;
									bSum += p.b;
									brightPixelCount++;
								}
							}
							float brightFrac = (pixels.Length > 0) ? (float)brightPixelCount / pixels.Length : 0.0f;

							if (!colorFromMeta && brightPixelCount > 0) {
								float avgR = (float)rSum / brightPixelCount;
								float avgG = (float)gSum / brightPixelCount;
								float avgB = (float)bSum / brightPixelCount;
								float maxChan = Math.Max(avgR, Math.Max(avgG, avgB));
								if (maxChan > 10.0f) {
									emissR = avgR / maxChan;
									emissG = avgG / maxChan;
									emissB = avgB / maxChan;
								}
							}

							// Nov 19 (L2 emission fix): D3's TF_LIGHT flag + table.gam colour say a
							// texture CASTS light of that colour (radiosity); they do not say the
							// surface itself GLOWS. The old code normalised the D3 colour to max 1.0
							// and multiplied by up to 0.75, so a 30-unit grate glowed exactly as hard
							// as a 1500-unit beacon and a dark metal grate glowed purple. A surface
							// glows only when it IS a light-emitting surface, judged generally:
							//   - its baked texture is predominantly bright (a light panel's face is
							//     mostly lit surface: bright-pixel fraction >= 0.5), or
							//   - D3's own light is genuinely intense (table.gam colour max >= 100:
							//     a strong beacon light), or
							//   - it is a forcefield / energy barrier, which glows by design, or
							//   - its hue comes from its own bright texels (no D3 colour), so the
							//     glow is grounded in real bright texels, not normalised D3 data.
							// Otherwise the D3 colour is radiosity data, not a glow: black emission,
							// _EMISSION off, exactly like any other non-fixture texture.
							bool isForcefield = lowerName.Contains("forcefield");
							bool isGlowingSurface = isForcefield
								|| brightFrac >= 0.5f
								|| d3LightMax >= 100.0f
								|| (!colorFromMeta && brightPixelCount > 0)
								// FIX-03: a texture the converter's lightmap fit admitted
								// (base or per-room dim variant) glows by measurement, even
								// when its level-mean colour is below the 100-unit beacon
								// threshold -- a dim variant's colour is dim BY DESIGN (it is
								// the room's own low mean), so the d3LightMax prong would
								// wrongly black it. Measured-but-not-admitted textures are
								// not in the sidecar's admitted tables, so they stay gated.
								|| RoomEmissionAdmits(matName, lowerName);
							if (!isGlowingSurface) {
								new CmdMaterialSetTexture(guid, "_EmissionMap", m_blackTexGuid).Serialize(m_serializer);
								var setEmissColorCmd = new CmdMaterialSetColor(guid, "_EmissionColor", new UnityEngine.Color(0.0f, 0.0f, 0.0f, 0.0f));
								setEmissColorCmd.Serialize(m_serializer);
								var disableEmissCmd = new CmdMaterialDisableKeyword(guid, "_EMISSION");
								disableEmissCmd.Serialize(m_serializer);
								Console.WriteLine($"[Texture] D3 light texture is NOT a glowing surface (dark texture, dim D3 light): {matName} -> {stockMatName} (brightFrac={brightFrac:F2}, d3Max={d3LightMax:F1})");
							} else {
								var setEmissTexCmd = new CmdMaterialSetTexture(guid, "_EmissionMap", texGuid);
								setEmissTexCmd.Serialize(m_serializer);

								string[] signKeywords = new string[] {
									"sign", "sighn", "deck", "monitor", "screen", "display", "billboard", "arrow", "insignia"
								};
								bool isBacklitSign = signKeywords.Any(kw => lowerName.Contains(kw));
								float maxEmissC = Math.Max(emissR, Math.Max(emissG, emissB));
								float minEmissC = Math.Min(emissR, Math.Min(emissG, emissB));
								float emissSat = (maxEmissC > 0.001f) ? ((maxEmissC - minEmissC) / maxEmissC) : 0.0f;
								// FIX-03 scale first (moved up from below): the admitted-fixture
								// gate needs it, and the sign floor is applied to it before it
								// multiplies emissMult.
								float emissionScale = GetEmissionScale(matName, lowerName);
								// Dec 8, 2026 (sign glow): a backlit sign is meant to be read,
								// so its emission is never scaled below half -- a dim variant
								// cannot black out a sign.
								if (isBacklitSign) {
									emissionScale = Math.Max(emissionScale, 0.5f);
								}
								// Dec 8, 2026 (sign glow + fixture-cap ride-along): a genuine
								// admitted light fixture -- the converter lightmap fit admitted
								// it AND its per-room scale is high (>= 0.9), i.e. the data
								// screens and the rib grid panels -- glows at full strength
								// instead of the 0.42 no-whiteout cap. The scale gate is what
								// keeps the big ribbed1 wall (scale 0.8586) and its dim variants
								// (0.085-0.39) out: they are admitted, but they are walls, not
								// fixtures, and must not glow bright.
								bool isAdmittedFixture = isLightFixture && RoomEmissionAdmits(matName, lowerName) && emissionScale >= 0.9f;
								bool isBrightFixture = isBacklitSign || isAdmittedFixture;
								float emissMult;
								if (emissSat < 0.32f) {
									// Low-saturation / white or lightly tinted fixture: cap emission to 0.42f and tint diffuse _Color by (emissR*0.75, emissG*0.75, emissB*0.75) so texel detail & subtle tints (e.g. ced blue lamp) stay crisp without HDR whiteout
									// Dec 8, 2026 (sign glow): the tint is for genuine fixtures
									// only. A non-fixture glowing surface (e.g. the ribbed1 wall,
									// whose emiss colour is the level-wide violet average) must not
									// have its diffuse dyed violet by it, and a backlit sign keeps
									// its true texel colours.
									if (isAdmittedFixture && !isBacklitSign) {
										new CmdMaterialSetColor(guid, "_Color", new UnityEngine.Color(emissR * 0.75f, emissG * 0.75f, emissB * 0.75f, 1.0f)).Serialize(m_serializer);
									}
									emissMult = isBrightFixture ? 1.0f : 0.42f;
								} else {
									// Chromatic fixture: capped at the same 0.42f no-whiteout level as
									// low-saturation fixtures (was 0.75f, 0.45f for signs) — light
									// panels still glow, they no longer blow out white.
									// Forcefields glow by design at their original strength: keep the
									// pre-change 0.75f chromatic multiplier — the 0.42f cap is for light
									// panels only (Nov 19 L2 emission fix, forcefield exemption).
									// Dec 8, 2026 (sign glow): backlit signs and admitted fixtures
									// glow at full strength (1.0f) instead of the 0.42f cap.
									emissMult = isForcefield ? 0.75f : (isBrightFixture ? 1.0f : 0.42f);
								}
								// FIX-03 (Dec 3, 2026 -- wash-out fix): proportional / per-room
								// emission from the converter's lightmap fit. The flat cap above
								// is now only the ceiling: the effective multiplier is
								// baseMult * emission_scale, where scale = clamp(L(T), 0, 0.42)
								// / 0.42 for an admitted texture (1.0 with no sidecar, 0.0 for
								// a measured-but-not-admitted texture, per-room for dim
								// variants). The glowing-surface gate above is unchanged --
								// a texture it rejects still gets black emission.
								emissMult = emissMult * emissionScale;

								var setEmissColorCmd = new CmdMaterialSetColor(guid, "_EmissionColor", new UnityEngine.Color(emissR * emissMult, emissG * emissMult, emissB * emissMult, 1.0f));
								setEmissColorCmd.Serialize(m_serializer);

								var enableEmissCmd = new CmdMaterialEnableKeyword(guid, "_EMISSION");
								enableEmissCmd.Serialize(m_serializer);

								Console.WriteLine($"[Texture] Emissive fixture enabled: {matName} -> {stockMatName} ({emissR:F2}, {emissG:F2}, {emissB:F2}, sat={emissSat:F2}, mult={emissMult:F2}, scale={emissionScale:F2}, brightFrac={brightFrac:F2}, d3Max={d3LightMax:F1})");
							}
						} else if (!isEmissiveLiquid) {
							new CmdMaterialSetTexture(guid, "_EmissionMap", m_blackTexGuid).Serialize(m_serializer);
							var setEmissColorCmd = new CmdMaterialSetColor(guid, "_EmissionColor", new UnityEngine.Color(0.0f, 0.0f, 0.0f, 0.0f));
							setEmissColorCmd.Serialize(m_serializer);

							var disableEmissCmd = new CmdMaterialDisableKeyword(guid, "_EMISSION");
							disableEmissCmd.Serialize(m_serializer);
						}

						Console.WriteLine($"[Texture] Baked custom texture: {matName} -> {stockMatName} ({w}x{h}, {tex.filterMode})");
					}
				} catch (Exception ex) {
					Console.WriteLine($"[Texture ERROR] Failed baking {customTexPath}: {ex.Message}");
				}
			} else {
				var cmd = new CmdAssetRegisterMaterial();
				cmd.materialAssetGuid = guid;
				cmd.geometryType = (int)mat.m_geomType;
				cmd.materialLookupName = mat.m_materialLookupName;
				cmd.Serialize(m_serializer);
			}

			return guid;
		}


		void DeleteComponent(Guid componentUid)
		{
			Guid parentGameObjectUid;
			if (!m_componentToParentGameObject.TryGetValue(componentUid, out parentGameObjectUid)) {
				return;
			}

			m_componentToParentGameObject.Remove(componentUid);
			m_componentProperties.Remove(componentUid);
			m_componentToType.Remove(componentUid);

			Dictionary<string, List<Guid>> componentMap = m_gameObjectUniverseWithComponents[parentGameObjectUid];
			foreach (var kvp in componentMap) {
				List<Guid> guids = kvp.Value;
				guids.Remove(componentUid);
			}

			MarkPhysicsSceneDirty();
		}

		void DeleteGameObject(Guid gameObjectUid)
		{
			// Make sure it is a valid GameObject
			Dictionary<string, List<Guid>> componentMap;
			if (!m_gameObjectUniverseWithComponents.TryGetValue(gameObjectUid, out componentMap)) {
				return;
			}

			MarkPhysicsSceneDirty();

			// Unlink all of the children
			Guid transformUID = componentMap["Transform"][0];
			foreach (Guid childTransformUID in m_childLinksByParentTransformComponent[transformUID]) {
				UnlinkTransformComponents(transformUID, childTransformUID);
			}

			// Unlink from the parent
			object parentTransformObj;
			if (m_gameObjectProperties[gameObjectUid].TryGetValue("parent", out parentTransformObj)) {
				Guid parentTransformUid = (Guid)parentTransformObj;
				if (parentTransformUid != Guid.Empty) {
					UnlinkTransformComponents(parentTransformUid, transformUID);
				}
			}

			// Get the list of components we'll need to remove
			List<Guid> allComponents = new List<Guid>();
			foreach (var kvp in componentMap) {
				allComponents.AddRange(kvp.Value);
			}

			// Cleanup the GameObject
			m_gameObjectUniverseWithComponents.Remove(gameObjectUid);
			m_gameObjectProperties.Remove(gameObjectUid);

			// Cleanup the Components
			foreach (var componentUid in allComponents) {
				m_componentToParentGameObject.Remove(componentUid);
				m_componentProperties.Remove(componentUid);
				m_componentToType.Remove(componentUid);
			}
		}

		Dictionary<string, object> GetGameObjectProperties(Guid gameObjectUid)
		{
			Dictionary<string, object> props;
			if (!m_gameObjectProperties.TryGetValue(gameObjectUid, out props)) {
				throw new Exception("Unknown GameObject");
			}
			return props;
		}

		Dictionary<string, object> GetComponentProperties(Guid componentUid)
		{
			Dictionary<string, object> props;
			if (!m_componentProperties.TryGetValue(componentUid, out props)) {
				throw new Exception("Unknown Component");
			}
			return props;
		}

		void LinkTransformComponents(Guid parentUID, Guid childUID)
		{
			MarkPhysicsSceneDirty();
			List<Guid> childs = m_childLinksByParentTransformComponent[parentUID];
			if (!childs.Contains(childUID)) {
				childs.Add(childUID);
			}
		}

		void UnlinkTransformComponents(Guid parentUID, Guid childUID)
		{
			MarkPhysicsSceneDirty();
			List<Guid> childs = m_childLinksByParentTransformComponent[parentUID];
			childs.Remove(childUID);
		}

		private class ComponentBroker : IComponentBroker
		{
			protected Guid m_componentUid;
			protected SceneBroker m_parentScene;
			protected bool m_isVirtual;

			public Guid InternalUID
			{
				get { return m_componentUid; }
			}

			public bool IsVirtual
			{
				get { return m_isVirtual; }
			}

			public ComponentBroker(SceneBroker scene, Guid componentUid, bool isVirtual)
			{
				m_componentUid = componentUid;
				m_parentScene = scene;
				m_isVirtual = isVirtual;
			}

			public IGameObjectBroker ownerGameObject
			{
				get { return new GameObjectBroker(m_parentScene, m_parentScene.GetComponentParentGameObject(m_componentUid)); }
			}

			static object PrepSpecialPropertyValue<TSource,TDest>(object value, System.Type originalType, System.Func<TSource,TDest> convert, out CmdGameObjectSetComponentProperty.TargetType tt)
			{
				if (originalType.IsArray) {
					tt = CmdGameObjectSetComponentProperty.TargetType.Array;
					TSource[] sourceValueArray = (TSource[])value;
					TDest[] outputValue = new TDest[sourceValueArray.Length];
					for (int i = 0; i < sourceValueArray.Length; ++i) {
						outputValue[i] = convert(sourceValueArray[i]);
					}
					return outputValue;
				}

				if (originalType.IsGenericType && originalType.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>)) {
					tt = CmdGameObjectSetComponentProperty.TargetType.List;
					List<TSource> sourceValueList = (List<TSource>)value;
					TDest[] outputValue = new TDest[sourceValueList.Count];
					for (int i = 0; i < sourceValueList.Count; ++i) {
						outputValue[i] = convert(sourceValueList[i]);
					}
					return outputValue;
				}

				tt = CmdGameObjectSetComponentProperty.TargetType.Singular;
				return convert((TSource)value);
			}

			public bool TryGetPropertyDuringExport<T>(string name, out T result)
			{
				if (m_isVirtual) {
					result = default(T);
					return false;
				}

				Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);
				if (properties == null) {
					result = default(T);
					return false;
				}

				object resultObj;
				if( !properties.TryGetValue( name, out resultObj ) ) {
					result = default(T);
					return false;
				}

				result = (T)resultObj;
				return true;
			}

			public void SetProperty<T>(string name, T value)
			{
				m_parentScene.MarkPhysicsSceneDirty();

				if (!m_isVirtual) {
					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);
					properties[name] = value;
				}

				CmdGameObjectSetComponentProperty.ValueNamespace ns = CmdGameObjectSetComponentProperty.ValueNamespace.None;
				CmdGameObjectSetComponentProperty.TargetType tt = CmdGameObjectSetComponentProperty.TargetType.Singular;

				Type originalType = typeof(T);
				Type elementType = originalType;
				if (elementType.IsArray) {
					elementType = elementType.GetElementType();
				} else if (elementType.IsGenericType && elementType.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>)) {
					elementType = elementType.GetGenericArguments()[0];
				}

				object valueToWrite = value;
				if (elementType == typeof(UnityEngine.Mesh) || elementType == typeof(LevelGeometry)) {
					// We have an asset reference
					ns = CmdGameObjectSetComponentProperty.ValueNamespace.Asset;
					valueToWrite = PrepSpecialPropertyValue<object, Guid>(value, originalType, (object asset) => {
						Guid assetGuid;
						if (m_parentScene.m_assetObjectToAssetGuid.TryGetValue(asset, out assetGuid)) {
							return assetGuid;
						}
						throw new SerializationFailureException();
					}, out tt);
				} else if (elementType == typeof(UnityEngine.Material)) {
					// We have a Material reference
					ns = CmdGameObjectSetComponentProperty.ValueNamespace.Asset;
					valueToWrite = PrepSpecialPropertyValue<UnityEngine.Material, Guid>(value, originalType, mat => m_parentScene.RegisterMaterialIfNeeded(mat), out tt);
				} else if (elementType == typeof(IGameObjectBroker) || elementType.IsSubclassOf(typeof(IGameObjectBroker))) {
					// We have some form of GameObject reference
					ns = CmdGameObjectSetComponentProperty.ValueNamespace.GameObject;
					valueToWrite = PrepSpecialPropertyValue<IGameObjectBroker, Guid>(value, originalType, x => x.InternalUID, out tt);
				} else if (elementType == typeof(IComponentBroker) || elementType == typeof(ITransformBroker) || elementType.IsSubclassOf(typeof(IComponentBroker))) {
					// We have some form of Component reference
					ns = CmdGameObjectSetComponentProperty.ValueNamespace.Component;
					valueToWrite = PrepSpecialPropertyValue<IComponentBroker, Guid>(value, originalType, x => x.InternalUID, out tt);
				} else if (OverloadLevelConvertSerializer.HasRegisteredSerializer(elementType)) {
					// We'll be able to serialize this with a registered serializer
				} else if (!value.GetType().IsValueType && value.GetType() != typeof(string)) {
					throw new SerializationFailureException();
				}

				var cmd = new CmdGameObjectSetComponentProperty();
				cmd.thisComponentGuid = m_componentUid;
				cmd.propertyName = name;
				cmd.propertyValue = valueToWrite;
				cmd.targetType = tt;
				cmd.propertyValueNamespace = ns;
				cmd.Serialize(m_parentScene.m_serializer);
			}
		}

		private class TransformBroker : ComponentBroker, ITransformBroker
		{
			public TransformBroker(SceneBroker scene, Guid transformComponentUid)
				 : base(scene, transformComponentUid, false)
			{
			}

			public ITransformBroker Parent
			{
				get
				{
					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);

					object parentProp;
					if (!properties.TryGetValue("parent", out parentProp)) {
						parentProp = Guid.Empty;
					}

					Guid parentTransformUID = (Guid)parentProp;
					if (parentTransformUID == Guid.Empty) {
						return null;
					}

					return new TransformBroker(m_parentScene, parentTransformUID);
				}

				set
				{
					m_parentScene.MarkPhysicsSceneDirty();

					var cmd = new CmdTransformSetParent();
					cmd.thisTransformGuid = m_componentUid;

					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);

					object oldParent;
					if (properties.TryGetValue("parent", out oldParent)) {
						Guid oldParentUID = (Guid)oldParent;
						if (oldParentUID != Guid.Empty) {
							m_parentScene.UnlinkTransformComponents(oldParentUID, m_componentUid);
						}
					}

					if (value == null) {
						properties["parent"] = Guid.Empty;
						cmd.newParentGuid = Guid.Empty;
					} else {
						Guid newParentUID = ((TransformBroker)value).m_componentUid;
						cmd.newParentGuid = newParentUID;
						properties["parent"] = newParentUID;
						m_parentScene.LinkTransformComponents(newParentUID, m_componentUid);
					}

					cmd.Serialize(m_parentScene.m_serializer);
				}
			}

			public int ChildCount
			{
				get { return m_parentScene.m_childLinksByParentTransformComponent[m_componentUid].Count; }
			}

			public UnityEngine.Vector3 Position
			{
				get
				{
					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);
					return (UnityEngine.Vector3)properties["position"];
				}

				set
				{
					m_parentScene.MarkPhysicsSceneDirty();
					SetProperty<UnityEngine.Vector3>("position", value);
				}
			}

			public UnityEngine.Quaternion Rotation
			{
				get
				{
					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);
					return (UnityEngine.Quaternion)properties["rotation"];
				}

				set
				{
					m_parentScene.MarkPhysicsSceneDirty();
					SetProperty<UnityEngine.Quaternion>("rotation", value);
				}
			}

			public UnityEngine.Vector3 LocalPosition
			{
				get
				{
					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);
					return (UnityEngine.Vector3)properties["localPosition"];
				}

				set
				{
					m_parentScene.MarkPhysicsSceneDirty();
					SetProperty<UnityEngine.Vector3>("localPosition", value);
				}
			}

			public UnityEngine.Quaternion LocalRotation
			{
				get
				{
					Dictionary<string, object> properties = m_parentScene.GetComponentProperties(m_componentUid);
					return (UnityEngine.Quaternion)properties["localRotation"];
				}

				set
				{
					m_parentScene.MarkPhysicsSceneDirty();
					SetProperty<UnityEngine.Quaternion>("localRotation", value);
				}
			}

			public ITransformBroker GetChild(int child)
			{
				List<Guid> childs = m_parentScene.m_childLinksByParentTransformComponent[m_componentUid];
				if (child < 0 || child >= childs.Count) {
					throw new Exception("Out of bounds getting a child");
				}

				Guid childTransformUID = childs[child];
				return new TransformBroker(m_parentScene, childTransformUID);
			}
		}

		private class GameObjectBroker : IGameObjectBroker
		{
			private Guid m_gameObjectUID;
			private Guid m_transformUID; // every GameObject will have a transform
			private SceneBroker m_parentScene;

			public Guid InternalUID
			{
				get { return m_gameObjectUID; }
			}

			public GameObjectBroker(SceneBroker scene, Guid uid)
			{
				m_parentScene = scene;
				m_gameObjectUID = uid;
				m_transformUID = scene.LookupGameObjectComponentsByType(uid, "Transform")[0];
			}

			public GameObjectBroker(SceneBroker scene, Guid uid, Guid transformUid)
			{
				m_parentScene = scene;
				m_gameObjectUID = uid;
				m_transformUID = transformUid;
			}

			public ITransformBroker Transform
			{
				get { return new TransformBroker(this.m_parentScene, this.m_transformUID); }
			}

			public string Tag
			{
				get
				{
					var props = m_parentScene.GetGameObjectProperties(this.m_gameObjectUID);

					object val;
					if (!props.TryGetValue("tag", out val)) {
						return string.Empty;
					}
					return (string)val;
				}

				set
				{
					var props = m_parentScene.GetGameObjectProperties(this.m_gameObjectUID);
					props["tag"] = value;

					var cmd = new CmdGameObjectSetTag();
					cmd.thisGameObjectGuid = this.m_gameObjectUID;
					cmd.tag = value;
					cmd.Serialize(m_parentScene.m_serializer);
				}
			}

			public string Name
			{
				get
				{
					var props = m_parentScene.GetGameObjectProperties(this.m_gameObjectUID);

					object val;
					if (!props.TryGetValue("name", out val)) {
						return string.Empty;
					}
					return (string)val;
				}

				set
				{
					var props = m_parentScene.GetGameObjectProperties(this.m_gameObjectUID);
					props["name"] = value;

					var cmd = new CmdGameObjectSetName();
					cmd.thisGameObjectGuid = this.m_gameObjectUID;
					cmd.name = value;
					cmd.Serialize(m_parentScene.m_serializer);
				}
			}

			public int Layer
			{
				get
				{
					var props = m_parentScene.GetGameObjectProperties(this.m_gameObjectUID);

					object val;
					if (!props.TryGetValue("layer", out val)) {
						return 0;
					}
					return (int)val;
				}

				set
				{
					m_parentScene.MarkPhysicsSceneDirty();

					var props = m_parentScene.GetGameObjectProperties(this.m_gameObjectUID);
					props["layer"] = value;

					var cmd = new CmdGameObjectSetLayer();
					cmd.thisGameObjectGuid = this.m_gameObjectUID;
					cmd.layer = value;
					cmd.Serialize(m_parentScene.m_serializer);
				}
			}

			public bool ActiveInHierarchy
			{
				get { return true; } // ????????
			}

			private IEnumerable<IGameObjectBroker> EnumerateChildren(bool includeDescendents)
			{
				List<Guid> children = m_parentScene.m_childLinksByParentTransformComponent[m_transformUID];
				foreach (Guid childTransformUID in children) {
					Guid childGameObjectUID = m_parentScene.GetComponentParentGameObject(childTransformUID);
					GameObjectBroker goBroker = new GameObjectBroker(m_parentScene, childGameObjectUID);
					yield return goBroker;
					if (includeDescendents) {
						// Need to go depth-first to keep same behavior as Unity
						foreach (var gchild in goBroker.EnumerateChildren(includeDescendents)) {
							yield return gchild;
						}
					}
				}
			}

			private IEnumerable<Guid> EnumerateComponentsInChildren(string componentTypeName, bool includeInactive)
			{
				// I don't think we care about includeInactive, since everything we
				// create is activeSelf=true by default, and there is no way to set something
				// as inactive.

				// First the current GameObject
				Guid[] components = m_parentScene.LookupGameObjectComponentsByType(m_gameObjectUID, componentTypeName);
				if (components != null && components.Length > 0) {
					foreach (var compUID in components) {
						yield return compUID;
					}
				}

				// Then all of the children
				foreach (var childGO in EnumerateChildren(true)) {
					components = m_parentScene.LookupGameObjectComponentsByType(((GameObjectBroker)childGO).m_gameObjectUID, componentTypeName);
					if (components != null && components.Length > 0) {
						foreach (var compUID in components) {
							yield return compUID;
						}
					}
				}
			}

			public IGameObjectBroker GetChildByName(string name)
			{
				string[] namePath = name.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
				if (namePath.Length == 0) {
					return null;
				}

				GameObjectBroker currObject = this;
				for (int currIndex = 0; currIndex < namePath.Length; ++currIndex) {
					currObject = currObject.EnumerateChildren(false)
						 .Where(go => go.Name == namePath[currIndex])
						 .Cast<GameObjectBroker>()
						 .DefaultIfEmpty(null)
						 .FirstOrDefault();
					if (currObject == null) {
						return null;
					}
				}

				return currObject;
			}

			public IComponentBroker AddComponent(string componentTypeName)
			{
				Guid componentUID = m_parentScene.CreateComponentOnGameObject(m_gameObjectUID, componentTypeName);
				if (componentUID == Guid.Empty) {
					return null;
				}
				m_parentScene.MarkPhysicsSceneDirty();

				return new ComponentBroker(m_parentScene, componentUID, false);
			}

			// NOTE: This is only supported functionality for the Unity Editor - NOT for the Overload Editor
			public IComponentBroker[] GetComponentsInChildren(string componentTypeName, bool includeInactive)
			{
				throw new Exception("GetComponentsInChildren is not supported in the Overload Editor");
			}

			public IComponentBroker GetComponentOnlyValidInExport(string componentTypeName)
			{
				Guid[] components = m_parentScene.LookupGameObjectComponentsByType(m_gameObjectUID, componentTypeName);
				if (components == null || components.Length == 0) {
					return null;
				}
				return new ComponentBroker(m_parentScene, components[0], false);
			}

			public IComponentBroker GetComponent(string componentTypeName)
			{
				Guid[] components = m_parentScene.LookupGameObjectComponentsByType(m_gameObjectUID, componentTypeName);
				if (components == null || components.Length == 0) {
					var guid = Guid.NewGuid();
					var cmd = new CmdGetComponentAtRuntime();
					cmd.includeChildren = false;
					cmd.componentName = componentTypeName;
					cmd.gameObjectGuid = this.m_gameObjectUID;
					cmd.searchResultGuid = guid;
					cmd.Serialize(m_parentScene.m_serializer);
					return new ComponentBroker(m_parentScene, guid, true);
				}

				return new ComponentBroker(m_parentScene, components[0], false);
			}

			public IComponentBroker GetComponentInChildren(string componentTypeName)
			{
				Guid[] foundComponents = EnumerateComponentsInChildren(componentTypeName, true).ToArray();
				if (foundComponents.Length == 0) {
					var guid = Guid.NewGuid();
					var cmd = new CmdGetComponentAtRuntime();
					cmd.includeChildren = true;
					cmd.componentName = componentTypeName;
					cmd.gameObjectGuid = this.m_gameObjectUID;
					cmd.searchResultGuid = guid;
					cmd.Serialize(m_parentScene.m_serializer);
					return new ComponentBroker(m_parentScene, guid, true);
				}

				return new ComponentBroker(m_parentScene, foundComponents[0], false);
			}
		}

		public IGameObjectBroker CreateRootGameObject(string name = "")
		{
			Guid goUID = CreateNewGameObject(CreateGameObjectSerializeMode.CreateNewGameObject, Guid.NewGuid());
			if (goUID == Guid.Empty) {
				return null;
			}

			var go = new GameObjectBroker(this, goUID);
			if (!string.IsNullOrEmpty(name)) {
				go.Name = name;
			}

			return go;
		}

		public IGameObjectBroker CreateInlinePrefab(Guid _prefabUID, string name = "")
		{
			Guid prefabUID = CreateNewGameObject(CreateGameObjectSerializeMode.CreateInlinePrefab, _prefabUID);
			if (prefabUID == Guid.Empty) {
				return null;
			}

			var go = new GameObjectBroker(this, prefabUID);
			if (!string.IsNullOrEmpty(name)) {
				go.Name = name;
			}

			return go;
		}

		public IGameObjectBroker[] GetRootGameObjects()
		{
			List<IGameObjectBroker> result = new List<IGameObjectBroker>();
			foreach (var kvp in m_gameObjectUniverseWithComponents) {
				var componentMap = kvp.Value;
				List<Guid> transformComponents;
				if (!componentMap.TryGetValue("Transform", out transformComponents)) {
					continue;
				}

				var transform = new TransformBroker(this, transformComponents[0]);
				if (transform.Parent != null) {
					// This is not a root GameObject
					continue;
				}

				result.Add(new GameObjectBroker(this, kvp.Key));
			}

			return result.ToArray();
		}

		// Consider removing this from the interface, it is only used during re-export
		//
		// Consider removing this.
		public void DestroyGameObject(IGameObjectBroker obj)
		{
			if (obj == null) {
				return;
			}

			Guid goUID = ((GameObjectBroker)obj).InternalUID;
			DeleteGameObject(goUID);
		}

		// Consider removing this from the interface, it is only used during re-export
		//
		// Consider removing this.
		public void DestroyComponent(IComponentBroker comp)
		{
			if (comp == null) {
				return;
			}

			Guid compUID = ((ComponentBroker)comp).InternalUID;
			DeleteComponent(compUID);
		}

		// Consider removing this from the interface, it is really only
		// used for checking on re-export, which we never handle.
		//
		// Consider removing this.
		public IGameObjectBroker FindGameObject(string name)
		{
			// 'Hand' - find any object by that name
			// '/Hand' - find a root level object
			// '/Monster/Arm/Hand'
			// 'Monster/Arm/Hand'
			string[] namePath = name.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
			Guid[] candidateList;
			if (name.Length > 0 && name[0] == '/') {
				// Search root-only GameObjects
				candidateList = m_gameObjectUniverseWithComponents
					 .Select(kvp => new { GOUID = kvp.Key, GameObjectProps = m_gameObjectProperties[kvp.Key], TransformProps = m_componentProperties[kvp.Value["Transform"][0]] })
					 .Where(x => (x.GameObjectProps.ContainsKey("name") && ((string)x.GameObjectProps["name"]) == namePath[0]) && (x.TransformProps.ContainsKey("parent") == false || ((Guid)x.TransformProps["parent"]) == Guid.Empty))
					 .Select(x => x.GOUID)
					 .ToArray();
			} else {
				// Search all GameObjects
				candidateList = m_gameObjectUniverseWithComponents
					 .Select(kvp => new { GOUID = kvp.Key, GameObjectProps = m_gameObjectProperties[kvp.Key] })
					 .Where(x => (x.GameObjectProps.ContainsKey("name") && ((string)x.GameObjectProps["name"]) == namePath[0]))
					 .Select(x => x.GOUID)
					 .ToArray();
			}

			// Continue through the remainder of the path (if one specified)
			for (int subPathIdx = 1; subPathIdx < namePath.Length; ++subPathIdx) {
				// Filter the candidateList to those that have children matching the next subPath
				string subPathName = namePath[subPathIdx];
				candidateList = candidateList
					 // Extract Transform GUID for this GameObject
					 .Select(gameObjectUID => m_gameObjectUniverseWithComponents[gameObjectUID]["Transform"][0])
					 // Select all of the children (Transforms) of the Transform
					 .SelectMany(parentTransformUID => m_childLinksByParentTransformComponent[parentTransformUID])
					 // Go from the Transform back to the GameObject
					 .Select(childTransformUID => m_componentToParentGameObject[childTransformUID])
					 // Lookup the GameObject properties
					 .Select(childGameObjectUID => new { GOUID = childGameObjectUID, GameObjectProps = m_gameObjectProperties[childGameObjectUID] })
					 // Filter to those that match the subPath name
					 .Where(x => x.GameObjectProps.ContainsKey("name") && ((string)x.GameObjectProps["name"]) == subPathName)
					 // Back to the GameObject GUID
					 .Select(x => x.GOUID)
					 .ToArray();
			}

			if (candidateList.Length == 0) {
				// No matches
				return null;
			}

			return new GameObjectBroker(this, candidateList[0]);
		}

		// Note: This function really isn't used in an important way for our purposes as
		// it is currently only used to see if we need to create the top level "Level" GameObject
		// or if it already exists. Since we are exporting fresh, it will never exist.
		//
		// If we ever really care about the results, we might want to abstract this into
		// the command stream and return proxy IGameObjectBroker objects that wouldn't actually
		// resolve until runtime. Lets not worry about that right now.
		//
		// Consider removing this.
		public IGameObjectBroker[] FindGameObjectsWithTag(string tag)
		{
			return m_gameObjectUniverseWithComponents
				 .Select(kvp => new { GOUID = kvp.Key, GameObjectProps = m_gameObjectProperties[kvp.Key] })
				 .Where(x => (x.GameObjectProps.ContainsKey("tag") && ((string)x.GameObjectProps["tag"]) == tag))
				 .Select(x => new GameObjectBroker(this, x.GOUID))
				 .Cast<IGameObjectBroker>()
				 .ToArray();
		}

		public void InitializeGameManager(string gm_name, IComponentBroker levelObjectInitializer)
		{
			// TODO: This whole function will get wrapped up in a command stream command which will
			// do this work at runtime instead of export time.
			var cmd = new CmdInitializeGameManager();
			cmd.gameManagerName = gm_name;
			cmd.levelObjectInitializerComponentGuid = ((ComponentBroker)levelObjectInitializer).InternalUID;
			cmd.Serialize(m_serializer);
		}

		public IGameObjectBroker InstantiatePrefab(IGameObjectBroker prefabObject)
		{
			Guid gameObjectUID = CreateNewGameObject(CreateGameObjectSerializeMode.NoCommand, Guid.NewGuid());
			var go = new GameObjectBroker(this, gameObjectUID);

			var cmd = new CmdInstantiatePrefab();
			cmd.prefabAssetReferenceGuid = prefabObject.InternalUID;
			cmd.resultGameObjectGuid = gameObjectUID;
			cmd.resultGameObjectTransformGuid = go.Transform.InternalUID;
			cmd.Serialize(m_serializer);

			return go;
		}

		public IGameObjectBroker FindAndLoadPrefabAsset(string prefabName)
		{
			// Fixup prefab names to match exact Overload resource naming
			string lower = prefabName.ToLowerInvariant();
			if (lower == "entity_item_hunter") {
				prefabName = "entity_item_hunter4pack";
			} else if (lower == "entity_item_falcon") {
				prefabName = "entity_item_falcon4pack";
			} else if (lower == "entity_item_upgrade_l1") {
				prefabName = "entity_item_upgrade_L1";
			} else if (lower == "entity_item_upgrade_l2") {
				prefabName = "entity_item_upgrade_L2";
			} else if (lower.StartsWith("entity_item_")) {
				prefabName = lower;
			} else if (lower.StartsWith("entity_light_")) {
				prefabName = lower;
			} else if (lower.StartsWith("entity_special_")) {
				prefabName = lower;
			} else if (lower.StartsWith("entity_prop_")) {
				prefabName = lower;
			} else if (lower.StartsWith("entity_trigger_")) {
				prefabName = lower;
			}

			Guid prefabAssetUID = Guid.NewGuid();

			var cmd = new CmdFindPrefabReference();
			cmd.prefabName = prefabName;
			cmd.prefabAssetReferenceGuid = prefabAssetUID;
			cmd.Serialize(m_serializer);

			// TODO: Maybe this GameObjectBroker should be flagged to not allow modification (it wouldn't make sense)
			return new GameObjectBroker(this, prefabAssetUID, Guid.Empty);
		}

		#region AssetDatabase functionality
		public void AssetDatabase_StartAssetEditing()
		{
			// I don't think we need to do anything here
		}

		public void AssetDatabase_StopAssetEditing()
		{
			// I don't think we need to do anything here
		}

		public void AssetDatabase_SaveAssets()
		{
			foreach (var obj in m_assetsToSerializeOnSave) {
				Guid assetId;
				if (!m_assetObjectToAssetGuid.TryGetValue(obj, out assetId)) {
					// TODO: Report error
					throw new SerializationFailureException();
				}

				var cmd = new CmdSaveAsset(assetId, obj);
				cmd.Serialize(m_serializer);
			}

			// Clear the list of assets to save
			m_assetsToSerializeOnSave.Clear();
		}

		public void AssetDatabase_Refresh()
		{
			// I don't think we need to do anything here
		}

		public void AssetDatabase_ImportAsset(string path)
		{
			// I don't think we need to do anything here
		}

		public void AssetDatabase_CreateAsset(UnityEngine.Object obj, string path)
		{
			if (m_assetPathToAssetDatabaseFileGuid.ContainsKey(path)) {
				throw new Exception(string.Format("The Asset \"{0}\" was already created", path));
			}

			// Create a Guid for the asset file
			Guid assetFileGuid = Guid.NewGuid();
			// Create a Guid for the asset
			Guid assetGuid = Guid.NewGuid();

			// Register
			m_assetObjectToAssetDatabaseFileGuid.Add(obj, assetFileGuid);
			m_assetPathToAssetDatabaseFileGuid.Add(path, assetFileGuid);
			m_assetObjectToAssetGuid.Add(obj, assetGuid);

			List<KeyValuePair<Guid, UnityEngine.Object>> objList = new List<KeyValuePair<Guid, UnityEngine.Object>>();
			m_assetDatabaseObjects.Add(assetFileGuid, objList);

			objList.Add(new KeyValuePair<Guid, UnityEngine.Object>(assetGuid, obj));
			m_assetsToSerializeOnSave.Add(obj);

			var cmdCreate = new CmdCreateAssetFile(path, assetFileGuid);
			cmdCreate.Serialize(m_serializer);

			Type objectType = obj.GetType();
			var cmdAdd = new CmdAddAssetToAssetFile(assetFileGuid, assetGuid, objectType);
			cmdAdd.Serialize(m_serializer);
		}

		public void AssetDatabase_AddObjectToAsset(UnityEngine.Object obj, UnityEngine.Object asset)
		{
			// Lookup the asset's file guid
			Guid assetFileGuid;
			if (!m_assetObjectToAssetDatabaseFileGuid.TryGetValue(asset, out assetFileGuid)) {
				throw new Exception("The asset has not been created via AssetDatabase_CreateAsset");
			}

			List<KeyValuePair<Guid, UnityEngine.Object>> objList = m_assetDatabaseObjects[assetFileGuid];

			// Create a Guid for the asset
			Guid assetGuid = Guid.NewGuid();

			objList.Add(new KeyValuePair<Guid, UnityEngine.Object>(assetGuid, obj));
			m_assetObjectToAssetGuid.Add(obj, assetGuid);
			m_assetsToSerializeOnSave.Add(obj);

			Type objectType = obj.GetType();
			var cmdAdd = new CmdAddAssetToAssetFile(assetFileGuid, assetGuid, objectType);
			cmdAdd.Serialize(m_serializer);
		}
		#endregion
	}
}
