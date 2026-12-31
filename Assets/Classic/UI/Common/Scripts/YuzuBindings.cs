using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ked.Samples.UI
{
    // Keep the old per-key PlayerPrefs keys, including third and later aliases.
    // The slot marker lets a secondary key stay in column two after clearing column one.
    public sealed class YuzuBindings
    {
        public readonly struct Chord : IEquatable<Chord>
        {
            public readonly KeyCode Key;
            public readonly bool Shift;
            public Chord(KeyCode key, bool shift = false) { Key = key; Shift = shift; }
            public bool Equals(Chord other) => other.Key == Key && other.Shift == Shift;
            public override bool Equals(object obj) => obj is Chord c && Equals(c);
            public override int GetHashCode() => ((int)Key * 2) + (Shift ? 1 : 0);
            public override string ToString() => (Shift ? "Shift+" : "") + Key;
        }

        static readonly Dictionary<KeyCode,YuzuCommand> Defaults = new()
        {
            [KeyCode.F2]=YuzuCommand.Save, [KeyCode.F3]=YuzuCommand.Load,
            [KeyCode.F5]=YuzuCommand.Save, [KeyCode.F6]=YuzuCommand.QuickSave,
            [KeyCode.F7]=YuzuCommand.Skip, [KeyCode.F8]=YuzuCommand.QuickLoad,
            [KeyCode.F9]=YuzuCommand.Load, [KeyCode.F10]=YuzuCommand.Title,
            [KeyCode.F11]=YuzuCommand.QuickSave, [KeyCode.F12]=YuzuCommand.QuickLoad,
            [KeyCode.Home]=YuzuCommand.Volume, [KeyCode.Delete]=YuzuCommand.HideWindow,
            [KeyCode.W]=YuzuCommand.Flowchart, [KeyCode.L]=YuzuCommand.Backlog,
            [KeyCode.H]=YuzuCommand.HideWindow, [KeyCode.V]=YuzuCommand.ReplayVoice,
            [KeyCode.N]=YuzuCommand.NextScene, [KeyCode.P]=YuzuCommand.PreviousScene,
            [KeyCode.Q]=YuzuCommand.NextChoice, [KeyCode.B]=YuzuCommand.PreviousChoice,
            [KeyCode.S]=YuzuCommand.QuickSave
        };

        // A/D/R/T, Space and navigation are owned by the playback poller / EventSystem.
        public static readonly KeyCode[] Keys = Defaults.Keys
            .Concat(Enumerable.Range((int)KeyCode.A,26).Select(i=>(KeyCode)i))
            .Concat(Enumerable.Range((int)KeyCode.Alpha0,10).Select(i=>(KeyCode)i))
            .Concat(new[] { KeyCode.F1, KeyCode.F4, KeyCode.End, KeyCode.Insert })
            .Where(k=>k is not (KeyCode.A or KeyCode.D or KeyCode.R or KeyCode.T))
            .Distinct().ToArray();
        readonly string prefix;
        readonly Dictionary<Chord,YuzuCommand> map = new();
        readonly Dictionary<YuzuCommand,List<Chord>> rows = new();

        public YuzuBindings(string scope)
        {
            prefix = scope + "key.";
            foreach (YuzuCommand id in Enum.GetValues(typeof(YuzuCommand)))
                rows.Add(id, new List<Chord> { default, default });
            foreach (var key in Keys)
            {
                Read(new Chord(key));
                if (key != KeyCode.V) Read(new Chord(key,true));
            }
        }

        void Read(Chord chord)
        {
            var fallback = !chord.Shift && Defaults.TryGetValue(chord.Key,out var value)
                ? value : YuzuCommand.Disabled;
            int raw = PlayerPrefs.GetInt(prefix+chord,(int)fallback);
            var command = raw is >=0 and <= (int)YuzuCommand.Disabled ? (YuzuCommand)raw : fallback;
            if (command == YuzuCommand.Disabled) return;
            var list = rows[command];
            int slot = PlayerPrefs.GetInt(prefix+chord+".slot",-1);
            if (slot >= Keys.Length * 2) slot = -1;
            while (list.Count <= slot) list.Add(default);
            if (slot < 0 || list[slot].Key != KeyCode.None)
                slot = list.FindIndex(k=>k.Key==KeyCode.None);
            if (slot<0) list.Add(chord);
            else list[slot]=chord;
            map[chord]=command;
        }

        public IReadOnlyList<Chord> Row(YuzuCommand id) => rows[id];
        public YuzuCommand Resolve(Chord key) =>
            map.TryGetValue(key, out var value) ? value : YuzuCommand.Disabled;

        // An existing assignment is never silently overwritten.
        public bool TryAssign(YuzuCommand id, int slot, Chord key)
        {
            if (id==YuzuCommand.Disabled || !rows.TryGetValue(id,out var list) ||
                slot<0 || slot>=list.Count) return false;
            var old = list[slot];
            if (old.Equals(key)) return true;
            if (key.Key != KeyCode.None &&
                (Array.IndexOf(Keys,key.Key)<0 || (key.Shift && key.Key==KeyCode.V) || map.ContainsKey(key)))
                return false;
            if (old.Key != KeyCode.None)
            {
                map.Remove(old);
                PlayerPrefs.SetInt(prefix+old,(int)YuzuCommand.Disabled);
                PlayerPrefs.DeleteKey(prefix+old+".slot");
            }
            list[slot]=key;
            if (key.Key!=KeyCode.None)
            {
                map[key]=id;
                PlayerPrefs.SetInt(prefix+key,(int)id);
            }
            // Remember the column for every alias even when loading a legacy, unordered binding.
            for (int i=0; i<list.Count; i++)
                if (list[i].Key!=KeyCode.None) PlayerPrefs.SetInt(prefix+list[i]+".slot",i);
            return true;
        }

        public void ClearOverrides()
        {
            foreach (var key in Keys)
                foreach (var chord in new[] { new Chord(key), new Chord(key,true) })
                {
                    PlayerPrefs.DeleteKey(prefix+chord);
                    PlayerPrefs.DeleteKey(prefix+chord+".slot");
                }
        }
    }
}
