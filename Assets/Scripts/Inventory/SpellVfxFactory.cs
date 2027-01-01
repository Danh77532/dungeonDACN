using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonDACN.Inventory
{
    /// <summary>
    /// Renders silky-smooth 60 FPS real-time elemental VFX for all 9 spells:
    /// Fireball, Water Wave, Lightning Bolt, Frost Shards, Nature Thorns,
    /// Sun Beam, Thunderstorm, Lunar Crescent, and Falling Meteor.
    /// Zero choppy 5-frame ghosting; uses procedural glow sprites, LineRenderers, and ParticleSystems.
    /// </summary>
    public static class SpellVfxFactory
    {
        static Sprite _glowSprite;
        static Sprite _ringSprite;
        static Sprite _shardSprite;
        static Sprite _crescentSprite;
        static Material _addMat;
        static Material _alphaMat;

        static Material GetAlphaMaterial()
        {
            if (_alphaMat != null) return _alphaMat;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null) _alphaMat = new Material(shader);
            return _alphaMat;
        }

        static Material GetAdditiveMaterial()
        {
            if (_addMat != null) return _addMat;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _addMat = new Material(shader);
                _addMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _addMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            }
            return _addMat ?? GetAlphaMaterial();
        }

        static Sprite GetGlowSprite()
        {
            if (_glowSprite != null) return _glowSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Clamp01(1f - d * 2.2f);
                    float halo = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    float a = Mathf.Clamp01(core * 0.9f + halo * 0.85f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _glowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return _glowSprite;
        }

        static Sprite GetRingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) * 9f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return _ringSprite;
        }

        static Sprite GetShardSprite()
        {
            if (_shardSprite != null) return _shardSprite;
            const int w = 48, h = 20;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float ny = (y - 9.5f) / 9.5f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - 23.5f) / 23.5f;
                    float env = 1f - Mathf.Abs(nx);
                    float a = Mathf.Clamp01((env * 0.88f - Mathf.Abs(ny)) * 4.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _shardSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
            return _shardSprite;
        }

        static Sprite GetCrescentSprite()
        {
            if (_crescentSprite != null) return _crescentSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < s; y++)
            {
                float ny = (y - 31.5f) / 31.5f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - 31.5f) / 31.5f;
                    float dOuter = Mathf.Sqrt(nx * nx + ny * ny);
                    float dInner = Mathf.Sqrt((nx + 0.38f) * (nx + 0.38f) + ny * ny * 1.08f);
                    float outerMask = Mathf.Clamp01((0.88f - dOuter) * 8f);
                    float innerCut = Mathf.Clamp01((dInner - 0.62f) * 8f);
                    float a = outerMask * innerCut;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _crescentSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 56f);
            return _crescentSprite;
        }

        public static void Cast(MonoBehaviour runner, SpellDefinition spell, Vector3 staffPos, Vector3 targetPos, float dirX, GameObject source)
        {
            if (runner == null || spell == null) return;
            switch (spell.Id)
            {
                case "fire_bolt":      runner.StartCoroutine(CoFireBolt(spell, staffPos, targetPos, dirX, source)); break;
                case "water_wave":     runner.StartCoroutine(CoWaterWave(spell, staffPos, targetPos, dirX, source)); break;
                case "spark_arc":      runner.StartCoroutine(CoSparkArc(spell, staffPos, targetPos, dirX, source)); break;
                case "frost_shards":   runner.StartCoroutine(CoFrostShards(spell, staffPos, targetPos, dirX, source)); break;
                case "thorn_volley":   runner.StartCoroutine(CoThornVolley(spell, source.transform.position, targetPos, dirX, source)); break;
                case "sun_beam":       runner.StartCoroutine(CoSunBeam(spell, staffPos, targetPos, dirX, source)); break;
                case "storm_barrage":  runner.StartCoroutine(CoStormBarrage(spell, targetPos, dirX, source)); break;
                case "lunar_crescent": runner.StartCoroutine(CoLunarCrescent(spell, staffPos, targetPos, dirX, source)); break;
                case "meteor_core":    runner.StartCoroutine(CoMeteorCore(spell, targetPos, dirX, source)); break;
                default:               runner.StartCoroutine(CoFireBolt(spell, staffPos, targetPos, dirX, source)); break;
            }
        }

        // ---------------- 1. CẦU LỬA (Smooth comet fireball + ember trail + explosion) ----------------
        static IEnumerator CoFireBolt(SpellDefinition spell, Vector3 from, Vector3 to, float dirX, GameObject source)
        {
            var orb = MakeGlow("VFX_FireBolt", from, new Color(1f, 0.42f, 0.12f, 1f), 1.35f, 18, true);
            var core = MakeGlow("Core", Vector3.zero, new Color(1f, 0.96f, 0.72f, 1f), 0.62f, 19, true, orb.transform);
            AttachTrailParticles(orb, new Color(1f, 0.55f, 0.15f), new Color(0.95f, 0.22f, 0.08f), 48f, 0.28f, 0.34f);

            float dist = Vector2.Distance(from, to);
            float dur = Mathf.Clamp(dist / 10.5f, 0.28f, 0.68f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = u * u * (3f - 2f * u);
                Vector3 p = Vector3.Lerp(from, to, ease);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.22f;
                orb.transform.position = p;
                orb.transform.localScale = Vector3.one * (1.15f + Mathf.Sin(u * 26f) * 0.12f);
                yield return null;
            }

            SpawnBurst(to, new Color(1f, 0.52f, 0.14f), 2.8f, 0.42f);
            SpawnRing(to, new Color(1f, 0.82f, 0.32f), 2.6f, 0.36f, false);
            DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);
            UnityEngine.Object.Destroy(orb, 0.35f);
            if (orb.TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
            if (core != null) UnityEngine.Object.Destroy(core);
        }

        // ---------------- 2. SÓNG NƯỚC (Glowing aqua orb + splash ripple) ----------------
        static IEnumerator CoWaterWave(SpellDefinition spell, Vector3 from, Vector3 to, float dirX, GameObject source)
        {
            var orb = MakeGlow("VFX_WaterWave", from, new Color(0.18f, 0.72f, 1f, 1f), 1.45f, 18, true);
            MakeGlow("Core", Vector3.zero, new Color(0.85f, 0.98f, 1f, 1f), 0.58f, 19, true, orb.transform);
            AttachTrailParticles(orb, new Color(0.35f, 0.88f, 1f), new Color(0.15f, 0.45f, 1f), 42f, 0.20f, 0.38f);

            float dist = Vector2.Distance(from, to);
            float dur = Mathf.Clamp(dist / 9.2f, 0.32f, 0.72f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                Vector3 p = Vector3.Lerp(from, to, u);
                p.y += Mathf.Sin(u * Mathf.PI * 2f) * 0.16f;
                orb.transform.position = p;
                float pulse = 1.25f + Mathf.Sin(u * 18f) * 0.14f;
                orb.transform.localScale = new Vector3(pulse * 1.15f, pulse * 0.92f, 1f);
                yield return null;
            }

            SpawnBurst(to, new Color(0.28f, 0.82f, 1f), 2.6f, 0.40f);
            SpawnRing(new Vector3(to.x, to.y - 0.6f, 0f), new Color(0.38f, 0.88f, 1f), 2.8f, 0.45f, true);
            DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);
            UnityEngine.Object.Destroy(orb, 0.35f);
            if (orb.TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
        }

        // ---------------- 3. TIA CHỚP (Crackling jagged lightning beam) ----------------
        static IEnumerator CoSparkArc(SpellDefinition spell, Vector3 from, Vector3 to, float dirX, GameObject source)
        {
            var outer = MakeLine("VFX_SparkOuter", new Color(1f, 0.88f, 0.25f, 0.95f), 0.22f, 18);
            var inner = MakeLine("VFX_SparkInner", new Color(1f, 1f, 0.95f, 1f), 0.08f, 19);
            var flash = MakeGlow("VFX_SparkFlash", to, new Color(1f, 0.92f, 0.45f, 1f), 1.8f, 20, true);

            DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);
            SpawnRing(to, new Color(1f, 0.92f, 0.35f), 2.1f, 0.32f, false);

            float dur = 0.42f;
            float t = 0f;
            float nextJitter = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float alpha = 1f - u * u;

                if (t >= nextJitter)
                {
                    nextJitter = t + 0.038f;
                    var pts = BuildLightningPoints(from, to, 11, 0.38f);
                    outer.positionCount = pts.Length;
                    outer.SetPositions(pts);
                    inner.positionCount = pts.Length;
                    inner.SetPositions(pts);
                }

                outer.startColor = outer.endColor = new Color(1f, 0.86f, 0.22f, alpha * 0.95f);
                inner.startColor = inner.endColor = new Color(1f, 1f, 0.95f, alpha);
                if (flash.TryGetComponent(out SpriteRenderer fsr))
                {
                    fsr.color = new Color(1f, 0.94f, 0.5f, alpha);
                    flash.transform.localScale = Vector3.one * (1.8f - u * 0.8f);
                }
                yield return null;
            }

            UnityEngine.Object.Destroy(outer.gameObject);
            UnityEngine.Object.Destroy(inner.gameObject);
            UnityEngine.Object.Destroy(flash);
        }

        // ---------------- 4. MẢNH BĂNG (Stream of 7 sharp ice shards) ----------------
        static IEnumerator CoFrostShards(SpellDefinition spell, Vector3 from, Vector3 to, float dirX, GameObject source)
        {
            const int count = 7;
            var hitSet = new HashSet<GameObject>();
            for (int i = 0; i < count; i++)
            {
                float spreadY = UnityEngine.Random.Range(-0.55f, 0.55f);
                Vector3 dst = to + new Vector3(0f, spreadY * 0.7f, 0f);
                Vector3 src = from + new Vector3(0f, spreadY * 0.35f, 0f);
                float delay = i * 0.055f;
                SpawnSingleShard(src, dst, dirX, spell.Damage / 3 + 2, spell.HitRadius * 0.9f, source, delay, hitSet);
                yield return new WaitForSeconds(0.055f);
            }
            yield return new WaitForSeconds(0.25f);
            DealAreaDamage(to, spell.HitRadius, Mathf.Max(1, spell.Damage / 2), dirX, source);
        }

        static void SpawnSingleShard(Vector3 from, Vector3 to, float dirX, int dmg, float radius, GameObject source, float _, HashSet<GameObject> __)
        {
            var go = new GameObject("VFX_IceShard");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetShardSprite();
            sr.color = new Color(0.72f, 0.95f, 1f, 1f);
            sr.sortingOrder = 18;
            sr.sharedMaterial = GetAdditiveMaterial();
            go.transform.right = (to - from).normalized;
            go.transform.localScale = new Vector3(1.1f, 0.85f, 1f);
            AttachTrailParticles(go, new Color(0.68f, 0.95f, 1f), new Color(0.35f, 0.78f, 1f), 26f, 0.14f, 0.28f);

            var mover = go.AddComponent<ShardMover>();
            mover.Init(from, to, 0.26f, dmg, radius, dirX, source);
        }

        // ---------------- 5. GAI SINH LINH (Rising ground vine spikes) ----------------
        static IEnumerator CoThornVolley(SpellDefinition spell, Vector3 playerPos, Vector3 to, float dirX, GameObject source)
        {
            float groundY = playerPos.y - 0.65f;
            float startX = playerPos.x + dirX * 1.1f;
            float endX = to.x;
            const int spikes = 8;

            var list = new List<GameObject>(spikes);
            for (int i = 0; i < spikes; i++)
            {
                float u = i / (float)(spikes - 1);
                float x = Mathf.Lerp(startX, endX, u);
                float h = Mathf.Lerp(0.85f, 2.0f, Mathf.Sin(u * Mathf.PI * 0.85f));
                var spike = new GameObject("VFX_Thorn");
                spike.transform.position = new Vector3(x, groundY, 0f);
                var sr = spike.AddComponent<SpriteRenderer>();
                sr.sprite = GetShardSprite();
                sr.color = new Color(0.28f, 0.92f, 0.45f, 1f);
                sr.sortingOrder = 17;
                sr.sharedMaterial = GetAlphaMaterial();
                spike.transform.rotation = Quaternion.Euler(0f, 0f, 82f * dirX);
                spike.transform.localScale = new Vector3(0.05f, 0.45f, 1f);
                list.Add(spike);

                if (i == spikes - 2)
                    DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);

                float grow = 0f;
                while (grow < 0.055f)
                {
                    grow += Time.deltaTime;
                    float g = Mathf.Clamp01(grow / 0.055f);
                    spike.transform.localScale = new Vector3(h * g, 0.72f, 1f);
                    spike.transform.position = new Vector3(x, groundY + h * g * 0.35f, 0f);
                    yield return null;
                }
            }

            SpawnBurst(new Vector3(endX, groundY + 0.5f, 0f), new Color(0.32f, 0.95f, 0.48f), 2.1f, 0.40f);
            yield return new WaitForSeconds(0.25f);

            float ft = 0f;
            while (ft < 0.32f)
            {
                ft += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(ft / 0.32f);
                foreach (var s in list)
                    if (s != null && s.TryGetComponent(out SpriteRenderer sr))
                        sr.color = new Color(0.28f, 0.92f, 0.45f, a);
                yield return null;
            }
            foreach (var s in list) if (s != null) UnityEngine.Object.Destroy(s);
        }

        // ---------------- 6. TIA QUANG MINH (Radiant golden beam) ----------------
        static IEnumerator CoSunBeam(SpellDefinition spell, Vector3 from, Vector3 to, float dirX, GameObject source)
        {
            Vector3 end = from + (to - from).normalized * Mathf.Max(7.2f, Vector2.Distance(from, to) + 1.5f);
            var halo = MakeLine("VFX_SunHalo", new Color(1f, 0.92f, 0.45f, 0.65f), 0.75f, 17);
            var core = MakeLine("VFX_SunCore", new Color(1f, 1f, 0.95f, 1f), 0.28f, 19);
            var flareA = MakeGlow("VFX_SunFlareA", from, new Color(1f, 0.96f, 0.62f, 1f), 2.0f, 20, true);
            var flareB = MakeGlow("VFX_SunFlareB", to, new Color(1f, 0.96f, 0.62f, 1f), 2.4f, 20, true);

            halo.positionCount = core.positionCount = 2;
            halo.SetPosition(0, from); halo.SetPosition(1, end);
            core.SetPosition(0, from); core.SetPosition(1, end);

            DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);
            SpawnRing(to, new Color(1f, 0.95f, 0.52f), 2.8f, 0.48f, false);

            float dur = 0.62f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float pulse = Mathf.Sin(u * Mathf.PI);
                halo.startWidth = halo.endWidth = 0.85f * pulse;
                core.startWidth = core.endWidth = 0.34f * pulse;
                halo.startColor = halo.endColor = new Color(1f, 0.90f, 0.42f, 0.72f * pulse);
                core.startColor = core.endColor = new Color(1f, 1f, 0.96f, pulse);
                flareA.transform.localScale = Vector3.one * (2.2f * pulse);
                flareB.transform.localScale = Vector3.one * (2.7f * pulse);
                yield return null;
            }

            UnityEngine.Object.Destroy(halo.gameObject);
            UnityEngine.Object.Destroy(core.gameObject);
            UnityEngine.Object.Destroy(flareA);
            UnityEngine.Object.Destroy(flareB);
        }

        // ---------------- 7. BÃO SẤM SÉT (Overhead storm cloud + 4 vertical bolts) ----------------
        static IEnumerator CoStormBarrage(SpellDefinition spell, Vector3 to, float dirX, GameObject source)
        {
            Vector3 sky = to + new Vector3(0f, 4.6f, 0f);
            var cloud = MakeGlow("VFX_StormCloud", sky, new Color(0.55f, 0.32f, 0.88f, 0.85f), 3.4f, 16, false);
            cloud.transform.localScale = new Vector3(4.2f, 1.4f, 1f);

            for (int i = 0; i < 4; i++)
            {
                float ox = (i - 1.5f) * 0.65f;
                Vector3 top = sky + new Vector3(ox, -0.2f, 0f);
                Vector3 bot = to + new Vector3(ox * 0.55f, -0.3f, 0f);
                var boltO = MakeLine("VFX_StormBoltO", new Color(0.76f, 0.48f, 1f, 0.95f), 0.24f, 18);
                var boltI = MakeLine("VFX_StormBoltI", new Color(0.96f, 0.92f, 1f, 1f), 0.08f, 19);
                var pts = BuildLightningPoints(top, bot, 9, 0.34f);
                boltO.positionCount = boltI.positionCount = pts.Length;
                boltO.SetPositions(pts); boltI.SetPositions(pts);

                SpawnRing(bot, new Color(0.82f, 0.56f, 1f), 1.9f, 0.30f, true);
                DungeonDACN.UI.CombatFeelFX.Shake(0.18f, 0.14f);
                if (i == 1 || i == 3)
                    DealAreaDamage(bot, spell.HitRadius, Mathf.Max(1, spell.Damage / 2), dirX, source);

                yield return new WaitForSeconds(0.11f);
                UnityEngine.Object.Destroy(boltO.gameObject);
                UnityEngine.Object.Destroy(boltI.gameObject);
                yield return new WaitForSeconds(0.05f);
            }

            float ft = 0f;
            while (ft < 0.28f)
            {
                ft += Time.deltaTime;
                if (cloud.TryGetComponent(out SpriteRenderer csr))
                    csr.color = new Color(0.55f, 0.32f, 0.88f, (1f - ft / 0.28f) * 0.85f);
                yield return null;
            }
            UnityEngine.Object.Destroy(cloud);
        }

        // ---------------- 8. TRĂNG LƯỠI LIỀM (Sweeping luminous crescent moon) ----------------
        static IEnumerator CoLunarCrescent(SpellDefinition spell, Vector3 from, Vector3 to, float dirX, GameObject source)
        {
            var go = new GameObject("VFX_LunarCrescent");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetCrescentSprite();
            sr.flipX = dirX < 0f;
            sr.color = new Color(0.82f, 0.92f, 1f, 1f);
            sr.sortingOrder = 19;
            sr.sharedMaterial = GetAdditiveMaterial();
            AttachTrailParticles(go, new Color(0.80f, 0.90f, 1f), new Color(0.45f, 0.65f, 1f), 38f, 0.16f, 0.42f);

            float dist = Vector2.Distance(from, to);
            float dur = Mathf.Clamp(dist / 9.5f, 0.36f, 0.78f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - u) * (1f - u);
                go.transform.position = Vector3.Lerp(from, to, ease);
                float s = Mathf.Lerp(1.0f, 2.25f, u);
                go.transform.localScale = Vector3.one * s;
                yield return null;
            }

            SpawnBurst(to, new Color(0.76f, 0.88f, 1f), 3.0f, 0.45f);
            SpawnRing(to, new Color(0.90f, 0.96f, 1f), 2.8f, 0.42f, false);
            DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);
            sr.enabled = false;
            UnityEngine.Object.Destroy(go, 0.40f);
        }

        // ---------------- 9. THIÊN THẠCH LỬA (Target ring + falling sky meteor + huge blast) ----------------
        static IEnumerator CoMeteorCore(SpellDefinition spell, Vector3 to, float dirX, GameObject source)
        {
            Vector3 ground = new Vector3(to.x, to.y - 0.55f, 0f);
            var warn = MakeRing("VFX_MeteorWarn", ground, new Color(1f, 0.28f, 0.14f, 0.9f), 2.6f, 15, true);
            warn.transform.localScale = new Vector3(2.8f, 0.9f, 1f);

            // Brief telegraph pulse so it feels weighty & dramatic
            float wt = 0f;
            while (wt < 0.22f)
            {
                wt += Time.deltaTime;
                float p = 0.75f + Mathf.Sin(wt * 28f) * 0.25f;
                if (warn.TryGetComponent(out SpriteRenderer wsr))
                    wsr.color = new Color(1f, 0.30f, 0.14f, p);
                yield return null;
            }

            Vector3 start = to + new Vector3(-dirX * 5.2f, 6.2f, 0f);
            var meteor = MakeGlow("VFX_Meteor", start, new Color(1f, 0.36f, 0.12f, 1f), 2.15f, 19, true);
            MakeGlow("Core", Vector3.zero, new Color(1f, 0.95f, 0.65f, 1f), 0.72f, 20, true, meteor.transform);
            AttachTrailParticles(meteor, new Color(1f, 0.65f, 0.2f), new Color(0.85f, 0.22f, 0.08f), 72f, 0.35f, 0.48f);

            float dur = 0.46f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float accel = u * u; // gravity acceleration
                meteor.transform.position = Vector3.Lerp(start, to, accel);
                yield return null;
            }

            SpawnBurst(to, new Color(1f, 0.42f, 0.12f), 4.2f, 0.56f);
            SpawnRing(ground, new Color(1f, 0.78f, 0.24f), 4.2f, 0.52f, true);
            DungeonDACN.UI.CombatFeelFX.Shake(0.36f, 0.32f);
            DungeonDACN.UI.CombatFeelFX.Hitstop(0.06f);
            DealAreaDamage(to, spell.HitRadius, spell.Damage, dirX, source);
            UnityEngine.Object.Destroy(warn);
            if (meteor.TryGetComponent(out SpriteRenderer msr)) msr.enabled = false;
            UnityEngine.Object.Destroy(meteor, 0.50f);
        }

        // ---------------- Helpers ----------------
        static Vector3[] BuildLightningPoints(Vector3 a, Vector3 b, int segments, float jitter)
        {
            var pts = new Vector3[segments + 1];
            Vector3 dir = b - a;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
            pts[0] = a;
            pts[segments] = b;
            for (int i = 1; i < segments; i++)
            {
                float u = i / (float)segments;
                float env = Mathf.Sin(u * Mathf.PI);
                pts[i] = Vector3.Lerp(a, b, u) + perp * UnityEngine.Random.Range(-jitter, jitter) * env;
            }
            return pts;
        }

        static GameObject MakeGlow(string name, Vector3 pos, Color col, float scale, int order, bool additive, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) { go.transform.SetParent(parent, false); go.transform.localPosition = pos; }
            else go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetGlowSprite();
            sr.color = col;
            sr.sortingOrder = order;
            sr.sharedMaterial = additive ? GetAdditiveMaterial() : GetAlphaMaterial();
            return go;
        }

        static GameObject MakeRing(string name, Vector3 pos, Color col, float scale, int order, bool flatEllipse)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.localScale = flatEllipse ? new Vector3(scale, scale * 0.36f, 1f) : Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetRingSprite();
            sr.color = col;
            sr.sortingOrder = order;
            sr.sharedMaterial = GetAdditiveMaterial();
            return go;
        }

        static LineRenderer MakeLine(string name, Color col, float width, int order)
        {
            var go = new GameObject(name);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.material = GetAdditiveMaterial();
            lr.sortingOrder = order;
            lr.startColor = lr.endColor = col;
            lr.startWidth = lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            return lr;
        }

        static void AttachTrailParticles(GameObject go, Color c1, Color c2, float rate, float size, float life)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size);
            main.startColor = c1;
            main.maxParticles = 48;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.16f;
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(c1, 0f), new GradientColorKey(c2, 0.55f), new GradientColorKey(c2, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sortingOrder = 17;
            pr.sharedMaterial = GetAdditiveMaterial();
        }

        static void SpawnBurst(Vector3 pos, Color col, float maxScale, float duration)
        {
            var go = MakeGlow("VFX_Burst", pos, col, 0.4f, 20, true);
            go.AddComponent<SmoothFadeExpand>().Init(col, 0.4f, maxScale, duration, false);
        }

        static void SpawnRing(Vector3 pos, Color col, float maxScale, float duration, bool flatEllipse)
        {
            var go = MakeRing("VFX_Ring", pos, col, 0.35f, 19, flatEllipse);
            go.AddComponent<SmoothFadeExpand>().Init(col, 0.35f, maxScale, duration, flatEllipse);
        }

        static void DealAreaDamage(Vector3 center, float radius, int amount, float dirX, GameObject source)
        {
            var hit = new HashSet<GameObject>();
            var cols = Physics2D.OverlapCircleAll(center, Mathf.Max(0.5f, radius));
            foreach (var c in cols)
            {
                if (c == null || c.isTrigger) continue;
                if (source != null && (c.gameObject == source || c.transform.IsChildOf(source.transform))) continue;
                if (c.CompareTag("Player")) continue;
                var dmg = c.GetComponentInParent<IDamageable>();
                if (dmg == null) continue;
                if (!hit.Add(c.transform.root.gameObject)) continue;
                dmg.TakeDamage(new DamageInfo
                {
                    Amount = amount,
                    Knockback = new Vector2(dirX * 3.5f, 1.5f),
                    Source = source,
                    IsMagic = true
                });
            }
        }

        class SmoothFadeExpand : MonoBehaviour
        {
            SpriteRenderer _sr;
            Color _col;
            float _startScale, _endScale, _dur, _t;
            bool _flat;

            public void Init(Color col, float s0, float s1, float dur, bool flat)
            {
                _sr = GetComponent<SpriteRenderer>();
                _col = col;
                _startScale = s0;
                _endScale = s1;
                _dur = Mathf.Max(0.05f, dur);
                _flat = flat;
            }

            void Update()
            {
                _t += Time.deltaTime;
                float u = Mathf.Clamp01(_t / _dur);
                float ease = 1f - (1f - u) * (1f - u);
                float s = Mathf.Lerp(_startScale, _endScale, ease);
                transform.localScale = _flat ? new Vector3(s, s * 0.36f, 1f) : Vector3.one * s;
                if (_sr != null)
                    _sr.color = new Color(_col.r, _col.g, _col.b, (1f - u) * _col.a);
                if (u >= 1f) Destroy(gameObject);
            }
        }

        class ShardMover : MonoBehaviour
        {
            Vector3 _from, _to;
            float _dur, _t, _radius, _dirX;
            int _dmg;
            GameObject _source;

            public void Init(Vector3 from, Vector3 to, float dur, int dmg, float radius, float dirX, GameObject source)
            {
                _from = from; _to = to; _dur = dur; _dmg = dmg; _radius = radius; _dirX = dirX; _source = source;
            }

            void Update()
            {
                _t += Time.deltaTime;
                float u = Mathf.Clamp01(_t / _dur);
                transform.position = Vector3.Lerp(_from, _to, u);
                if (u >= 1f)
                {
                    SpawnBurst(_to, new Color(0.68f, 0.94f, 1f), 1.15f, 0.24f);
                    DealAreaDamage(_to, _radius, _dmg, _dirX, _source);
                    if (TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
                    Destroy(gameObject, 0.25f);
                    enabled = false;
                }
            }
        }
    }
}
