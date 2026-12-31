using System;
using System.Collections.Generic;
using System.Linq;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        private sealed class SpeakerRow
        {
            public string Id;
            public string Name;
            public string Sample;
        }

        private List<SpeakerRow> _speakers;
        private int _speakerRevision;

        // 프로젝트에 실제로 있는 파일만 대상으로 삼고, 미리 듣기를 누르기 전에는 WAV를 읽지 않는다.
        private List<SpeakerRow> Voices()
        {
            int revision = Library?.ReadingRevision ?? -1;
            if (_speakers != null && _speakerRevision == revision) return _speakers;
            _speakerRevision = revision;
            var found = new Dictionary<string, SpeakerRow>(StringComparer.Ordinal);
            bool Available(string key) => ProjectSounds.FindPath(key) != null;
            if (Library != null)
            {
                foreach (string id in Library.Scripts.LineIds)
                {
                    if (!Library.Scripts.TryFindLine(id, out var line) || line.Anchors == null) continue;
                    string clip = LineVoiceController.FindLineVoiceKey(line.Anchors);
                    if (!Available(clip)) continue;
                    if (!Library.HasRead(line)) continue;
                    string speaker = ClassicLibrary.Speaker(line);
                    if (speaker.Length == 0 || string.IsNullOrWhiteSpace(line.Speaker) || found.ContainsKey(speaker))
                        continue;
                    found.Add(speaker, new SpeakerRow { Id = speaker, Name = line.Speaker, Sample = clip });
                }
            }
            _speakers = found.Values.OrderBy(v => v.Name, StringComparer.Ordinal).ToList();
            return _speakers;
        }

        private float VoiceGain(string id)
        {
            if (string.IsNullOrEmpty(id) || !SettingsValues.CharacterVoices.TryGetValue(id, out var row)) return 1;
            return row.On ? row.Volume : 0;
        }

        private void OpenVoices(int first)
        {
            var rows = Voices();
            var view = Dialog<VoiceDialog>(T("화자별 음량", "Speaker levels"), CloseDialog);
            view.Present(first, rows.Count, OpenVoices, CloseDialog,
                Volume?.VoiceVolume ?? DefaultChannelVolume, SettingsValues.Muted,
                value => HandleVolumeChanged(VolumeChannel.Voice, value), HandleMuteChanged);

            for (int i = first; i < Math.Min(rows.Count, first + view.PageSize); i++)
            {
                var speaker = rows[i];
                SettingsValues.CharacterVoices.TryGetValue(speaker.Id, out var row);
                void Refresh()
                {
                    SettingsValues.Store();
                    _audio?.Voice?.RefreshVolume();
                }
                view.SetRow(i - first, speaker.Name, row?.Volume ?? 1f, row?.On ?? true,
                    value => { _settings.SetCharacterVolume(speaker.Id, value); Refresh(); },
                    on => { _settings.SetCharacterVoiceOn(speaker.Id, on); Refresh(); },
                    () => ProjectSounds.Resolve(speaker.Sample));
            }
        }
    }
}
