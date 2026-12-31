using System;
using System.Collections.Generic;
using System.Linq;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        private bool CanOpenArchive()
        {
            if (Library?.Scripts == null || _story?.Chapters.Count is not > 0) return false;
            return Album().Count > 0 || ClassicMusic.Tracks(Library).Count > 0 ||
                ArchiveEntries(ArchiveKind.Scenes).Count > 0 || ArchiveEntries(ArchiveKind.Notes).Count > 0 ||
                ArchiveEntries(ArchiveKind.Epilogue).Count > 0;
        }

        private string PlaceName(string key)
        {
            if (!Library.Bazaar) return key.Replace('_', ' ');
            return key switch
            {
                "bazaar_street_day" => T("모래 시장", "Dune Bazaar"),
                "dune_day" => T("한낮의 모래 언덕", "Dunes at noon"),
                "dune_dusk" => T("해 질 무렵", "At dusk"),
                "tent_inside_day" => T("상회의 천막", "Merchant tent"),
                "tunnel_inside" => T("옛 물길", "Old waterway"),
                _ => key.Replace('_', ' ')
            };
        }

        private List<string> Album()
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in Library.Scripts.LineIds)
            {
                if (!Library.Scripts.TryFindLine(id, out var line) || line.Anchors == null) continue;
                foreach (var anchor in line.Anchors)
                    foreach (var at in anchor.Commands)
                        if (at.Command.Name == "bg_spawn" || at.Command.Name == "bg_sprite")
                        {
                            string key = ClassicLibrary.BackgroundKey(at.Command.Arg(1));
                            if (key != null && ClassicLibrary.BackgroundFile(key) != null) keys.Add(key);
                        }
            }
            return keys
                .OrderBy(k => k, StringComparer.Ordinal).ToList();
        }

        private string Afterword(bool trusted) => trusted
            ? T("여행자는 모래 위에 샛길을 그렸다.\n마루는 바람이 지우기 전에 지도를 베꼈다.",
                "The traveler drew a path in the sand.\nMaru copied it before the wind could erase it.")
            : T("해가 지자 마루는 등불을 챙겼다.\n아무도 가르쳐 주지 않은 길을 찾으러 갈 참이었다.",
                "At dusk, Maru packed a lantern.\nIt was time to find a way through.");

    }
}
