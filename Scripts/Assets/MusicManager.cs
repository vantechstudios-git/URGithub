using UnityEngine;

namespace CircleRoyale
{
    public enum MusicTrackType
    {
        None,
        Lobby,
        Match,
        MatchPhase4,
        Combat,
        NearDeath
    }

    /// <summary>
    /// Controls dynamic adaptive music using AudioOverrideBank clips:
    /// - Lobby & Shooting Range -> music_lobby
    /// - Match exploration (Phase 1-3) -> music_match (pauses & resumes where it left off)
    /// - Match exploration (Phase 4+) -> music_match_phase4 (falls back to music_match if unassigned)
    /// - Active Combat (near enemies + sustained firing/fighting) -> music_combat (pauses & resumes)
    /// - Critical HP / Downed -> music_near_death
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        private const float MaxMusicVolume = 0.384f;
        private const float FadeDurationSeconds = 1.85f;

        private AudioSource _lobbySrc;
        private AudioSource _matchSrc;
        private AudioSource _matchPhase4Src;
        private AudioSource _combatSrc;
        private AudioSource _nearDeathSrc;

        private readonly bool[] _wasStarted = new bool[5];
        private readonly float[] _trackBlend = new float[5];
        private MusicTrackType _targetTrack = MusicTrackType.Lobby;
        private float _stateEvalTimer;
        private float _sustainedFireAccum;
        private float _combatHoldUntil;
        private float _lastTrackedHp = 100f;
        private float _lastTrackedShield;
        private int _lastShotsFired;
        private float _lastDamageDealt;

        private void Awake()
        {
            _lobbySrc = CreateMusicSource("Music_Lobby");
            _matchSrc = CreateMusicSource("Music_Match");
            _matchPhase4Src = CreateMusicSource("Music_MatchPhase4");
            _combatSrc = CreateMusicSource("Music_Combat");
            _nearDeathSrc = CreateMusicSource("Music_NearDeath");
            RefreshClips();
        }

        private AudioSource CreateMusicSource(string goName)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(transform);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.priority = 200;
            src.bypassEffects = true;
            src.bypassListenerEffects = true;
            src.bypassReverbZones = true;
            return src;
        }

        public void RefreshClips()
        {
            var bank = AudioOverrideBank.Instance;
            if (bank == null) return;
            _lobbySrc.clip = bank.GetOverride("music_lobby");
            _matchSrc.clip = bank.GetOverride("music_match");
            _matchPhase4Src.clip = bank.GetOverride("music_match_phase4");
            _combatSrc.clip = bank.GetOverride("music_combat");
            _nearDeathSrc.clip = bank.GetOverride("music_near_death");
            _lobbySrc.clip?.LoadAudioData();
            _matchSrc.clip?.LoadAudioData();
            _matchPhase4Src.clip?.LoadAudioData();
            _combatSrc.clip?.LoadAudioData();
            _nearDeathSrc.clip?.LoadAudioData();
        }

        public void ResetMatchTracks()
        {
            StopAndReset(_matchSrc, 1);
            StopAndReset(_combatSrc, 2);
            StopAndReset(_nearDeathSrc, 3);
            StopAndReset(_matchPhase4Src, 4);
            _sustainedFireAccum = 0f;
            _combatHoldUntil = 0f;
            _lastTrackedHp = 100f;
            _lastTrackedShield = 0f;
            _lastShotsFired = 0;
            _lastDamageDealt = 0f;
        }

        private void StopAndReset(AudioSource src, int idx)
        {
            if (src == null) return;
            src.Stop();
            src.time = 0f;
            src.volume = 0f;
            _wasStarted[idx] = false;
            _trackBlend[idx] = 0f;
        }

        private void Update()
        {
            _stateEvalTimer -= Time.unscaledDeltaTime;
            if (_stateEvalTimer <= 0f)
            {
                _stateEvalTimer = 0.12f;
                _targetTrack = EvaluateTargetTrack();
            }

            UpdateTrackFade(_lobbySrc, 0, _targetTrack == MusicTrackType.Lobby, 0.75f);
            UpdateTrackFade(_matchSrc, 1, _targetTrack == MusicTrackType.Match, 0.65f);
            UpdateTrackFade(_combatSrc, 2, _targetTrack == MusicTrackType.Combat);
            UpdateTrackFade(_nearDeathSrc, 3, _targetTrack == MusicTrackType.NearDeath);
            UpdateTrackFade(_matchPhase4Src, 4, _targetTrack == MusicTrackType.MatchPhase4, 0.68f);
        }

        private MusicTrackType GetMainMatchTrack(GameManager gm)
        {
            bool isPhase4Plus = gm != null && gm.StormZone != null && gm.StormZone.IsZoneRevealed && gm.StormZone.CurrentPhaseIndex >= 3;
            if (isPhase4Plus && _matchPhase4Src != null && _matchPhase4Src.clip != null)
                return MusicTrackType.MatchPhase4;
            return MusicTrackType.Match;
        }

        private MusicTrackType EvaluateTargetTrack()
        {
            var gm = GameManager.Instance;
            if (gm == null) return MusicTrackType.Lobby;

            if (gm.State == GameState.Lobby || gm.IsLobbyDemo || gm.IsShootingRange || gm.State == GameState.Generating)
            {
                _sustainedFireAccum = 0f;
                _combatHoldUntil = 0f;
                return MusicTrackType.Lobby;
            }

            if (gm.State == GameState.Victory || gm.State == GameState.Defeat)
                return MusicTrackType.None;

            var player = gm.LocalPlayer;
            if (player == null || !player.IsAlive)
                return GetMainMatchTrack(gm);

            // Near Death priority
            if (player.IsDowned || player.Health <= 28f)
                return MusicTrackType.NearDeath;

            // Detect actual damage taken (HP or Shield) or damage dealt
            if (player.Health < _lastTrackedHp - 0.5f || player.Shield < _lastTrackedShield - 0.5f || player.DamageDealt > _lastDamageDealt + 0.5f)
            {
                _combatHoldUntil = Mathf.Max(_combatHoldUntil, Time.unscaledTime + 6.5f);
            }
            _lastTrackedHp = player.Health;
            _lastTrackedShield = player.Shield;
            _lastDamageDealt = player.DamageDealt;

            // Count actual shots fired (a single accidental shot never triggers combat music)
            int newShots = Mathf.Max(0, player.ShotsFired - _lastShotsFired);
            _lastShotsFired = player.ShotsFired;
            if (newShots > 0)
                _sustainedFireAccum = Mathf.Min(8f, _sustainedFireAccum + newShots);
            else
                _sustainedFireAccum = Mathf.Max(0f, _sustainedFireAccum - 0.14f);

            // Check enemy proximity (within 18m)
            bool enemyClose = false;
            Vector2 pPos = player.transform.position;
            var all = gm.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || !c.IsAlive || c == player || player.IsSameTeam(c) || c.IsDropping) continue;
                if (((Vector2)c.transform.position - pPos).sqrMagnitude <= 18f * 18f)
                {
                    enemyClose = true;
                    break;
                }
            }

            if ((enemyClose && _sustainedFireAccum >= 3.0f) || _sustainedFireAccum >= 5.0f)
            {
                _combatHoldUntil = Time.unscaledTime + 6.5f;
            }

            return Time.unscaledTime < _combatHoldUntil ? MusicTrackType.Combat : GetMainMatchTrack(gm);
        }

        private void UpdateTrackFade(AudioSource src, int idx, bool isTarget, float volumeScale = 1f)
        {
            if (src == null) return;
            if (src.clip == null)
            {
                var bank = AudioOverrideBank.Instance;
                if (bank != null) RefreshClips();
                if (src.clip == null) return;
            }

            float step = Time.unscaledDeltaTime / FadeDurationSeconds;
            if (isTarget)
            {
                if (!src.isPlaying)
                {
                    if (_wasStarted[idx])
                        src.UnPause();
                    else
                    {
                        src.Play();
                        _wasStarted[idx] = true;
                    }
                }
                _trackBlend[idx] = Mathf.Min(1f, _trackBlend[idx] + step);
                float curved = Mathf.SmoothStep(0f, 1f, _trackBlend[idx]);
                src.volume = MaxMusicVolume * volumeScale * curved;
            }
            else
            {
                _trackBlend[idx] = Mathf.Max(0f, _trackBlend[idx] - step);
                float curved = Mathf.SmoothStep(0f, 1f, _trackBlend[idx]);
                src.volume = MaxMusicVolume * volumeScale * curved;
                if (_trackBlend[idx] <= 0.001f && src.isPlaying)
                {
                    src.Pause();
                }
            }
        }
    }
}
