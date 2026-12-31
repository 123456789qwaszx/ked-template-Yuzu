using Ked.AssetKeys;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ked.Samples.UI
{
    // 감상실은 재생할 때만 음원을 로드한다. 같은 곡이 여러 장면에 있으면 한 번만 등록한다.
    internal static class ClassicMusic
    {
        internal sealed class Track
        {
            public string Title;
            public bool Unlocked;
            public Action Listen;
            public Func<AudioClip> Load;
        }

        internal static List<Track> Tracks(ClassicLibrary library)
        {
            var result = new List<Track>();
            if (library?.Scripts == null) return result;
            var found = new Dictionary<string, Track>(StringComparer.OrdinalIgnoreCase);

            void Add(string key, string title, bool unlocked)
            {
                if (string.IsNullOrEmpty(key) || ProjectSounds.FindPath(key) == null) return;
                key = AssetKey.Parse(AssetKind.Audio, key).Value;
                if (found.TryGetValue(key, out var prior))
                {
                    prior.Unlocked |= unlocked;
                    return;
                }
                var track = new Track
                {
                    Title = title,
                    Unlocked = unlocked,
                    Listen = () => library.MarkVisited("music/" + key),
                    Load = () => ProjectSounds.Resolve(key)
                };
                found.Add(key, track);
                result.Add(track);
            }

            Add("title", library.Title, true);
            foreach (string id in library.Scripts.LineIds)
            {
                if (!library.Scripts.TryFindLine(id, out var line) || line.Anchors == null) continue;
                foreach (var anchor in line.Anchors)
                foreach (var at in anchor.Commands)
                {
                    if (at.Command.Name != "bgm") continue;
                    string key = at.Command.Arg(0);
                    if (string.IsNullOrEmpty(key)) continue;
                    Add(key, key.Substring(key.LastIndexOf('/') + 1).Replace('_', ' '), library.HasRead(line));
                }
            }
            return result;
        }
    }
}
