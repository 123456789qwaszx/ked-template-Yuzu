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
            public string Label => (Shift ? "Shift+" : "") + (Key switch {
                KeyCode.LeftControl => "Ctrl", KeyCode.Return => "Enter", KeyCode.None => "—",
                >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)Key-(int)KeyCode.Alpha0).ToString(),
                _ => Key.ToString()
            });
        }

        static readonly Dictionary<Chord,YuzuCommand> Defaults = new()
        {
            [new(KeyCode.F2)]=YuzuCommand.Save, [new(KeyCode.S,true)]=YuzuCommand.Save,
            [new(KeyCode.F3)]=YuzuCommand.Load, [new(KeyCode.L)]=YuzuCommand.Load,
            [new(KeyCode.S)]=YuzuCommand.DirectSave, [new(KeyCode.F11)]=YuzuCommand.QuickSave,
            [new(KeyCode.F12)]=YuzuCommand.QuickLoad, [new(KeyCode.F8)]=YuzuCommand.Settings,
            [new(KeyCode.F4)]=YuzuCommand.Resolution, [new(KeyCode.Return)]=YuzuCommand.Advance,
            [new(KeyCode.Space)]=YuzuCommand.Advance, [new(KeyCode.F6)]=YuzuCommand.Auto,
            [new(KeyCode.A)]=YuzuCommand.Auto, [new(KeyCode.F7)]=YuzuCommand.Skip, [new(KeyCode.F)]=YuzuCommand.Skip,
            [new(KeyCode.LeftControl)]=YuzuCommand.HoldSkip, [new(KeyCode.N)]=YuzuCommand.NextScene,
            [new(KeyCode.Q)]=YuzuCommand.NextChoice, [new(KeyCode.F5)]=YuzuCommand.Backlog,
            [new(KeyCode.R)]=YuzuCommand.Backlog, [new(KeyCode.PageUp)]=YuzuCommand.LogUp,
            [new(KeyCode.PageDown)]=YuzuCommand.LogDown, [new(KeyCode.Backspace)]=YuzuCommand.PreviousLine,
            [new(KeyCode.D)]=YuzuCommand.ReverseSkip, [new(KeyCode.P)]=YuzuCommand.PreviousScene,
            [new(KeyCode.B)]=YuzuCommand.PreviousChoice, [new(KeyCode.W)]=YuzuCommand.Flowchart,
            [new(KeyCode.F10)]=YuzuCommand.Title, [new(KeyCode.Home)]=YuzuCommand.Volume,
            [new(KeyCode.Delete)]=YuzuCommand.HideWindow, [new(KeyCode.F9)]=YuzuCommand.ReplayVoice,
            [new(KeyCode.V)]=YuzuCommand.FavoriteVoice, [new(KeyCode.V,true)]=YuzuCommand.VoiceList
        };

        public static bool Fixed(KeyCode key) => key is KeyCode.Return or KeyCode.LeftControl
            or KeyCode.PageUp or KeyCode.PageDown or KeyCode.Backspace;

        public static readonly KeyCode[] Keys = Defaults.Keys.Select(c=>c.Key)
            .Concat(Enumerable.Range((int)KeyCode.A,26).Select(i=>(KeyCode)i))
            .Concat(Enumerable.Range((int)KeyCode.Alpha0,10).Select(i=>(KeyCode)i))
            .Concat(new[]{KeyCode.F1,KeyCode.End,KeyCode.Insert})
            .Distinct().ToArray();

        // The first version stored column markers on otherwise untouched aliases.
        static YuzuCommand OldDefault(KeyCode key) => key switch {
            KeyCode.S or KeyCode.F6 => YuzuCommand.QuickSave, KeyCode.F5 => YuzuCommand.Save,
            KeyCode.L => YuzuCommand.Backlog, KeyCode.F8 => YuzuCommand.QuickLoad,
            KeyCode.F9 => YuzuCommand.Load, KeyCode.V => YuzuCommand.ReplayVoice,
            KeyCode.H => YuzuCommand.HideWindow, _ => YuzuCommand.Disabled
        };
        readonly string prefix;
        readonly Dictionary<Chord,YuzuCommand> map = new();
        readonly Dictionary<YuzuCommand,List<Chord>> rows = new();

        public YuzuBindings(string scope)
        {
            prefix = scope + "key.";
            foreach (YuzuCommand id in Enum.GetValues(typeof(YuzuCommand)))
                rows.Add(id, new List<Chord> { default, default });
            foreach (var chord in Defaults.Keys.Where(c=>Fixed(c.Key))) Read(chord,Defaults[chord],0);
            var assigned=new HashSet<Chord>();
            foreach (var key in Keys)
            {
                if (Fixed(key)) continue;
                foreach (var chord in new[]{new Chord(key),new Chord(key,true)})
                {
                    int slot=PlayerPrefs.GetInt(prefix+chord+".slot",-1);
                    bool custom=PlayerPrefs.HasKey(prefix+chord);
                    if (!custom && slot<0) continue;
                    var fallback=Defaults.TryGetValue(chord,out var current) ? current : YuzuCommand.Disabled;
                    if (!custom && !chord.Shift && OldDefault(key)!=YuzuCommand.Disabled)
                        fallback=OldDefault(key);
                    var value=(YuzuCommand)PlayerPrefs.GetInt(prefix+chord,(int)fallback);
                    if (value!=YuzuCommand.Disabled && Array.IndexOf(YuzuCommands.LegacyKeyboard,value)<0 &&
                        Array.IndexOf(YuzuCommands.Keyboard,value)<0) continue;
                    assigned.Add(chord);
                    Read(chord,value,slot);
                }
            }
            foreach (var pair in Defaults)
                if (!Fixed(pair.Key.Key) && !assigned.Contains(pair.Key)) Read(pair.Key,pair.Value,-1);
        }

        void Read(Chord chord,YuzuCommand command,int slot)
        {
            if (command == YuzuCommand.Disabled) return;
            var list = rows[command];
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
            if (!rows.TryGetValue(id,out var list) || slot<0 || slot>=list.Count) return false;
            bool clearLegacy=key.Key==KeyCode.None && Array.IndexOf(YuzuCommands.LegacyKeyboard,id)>=0;
            if (!clearLegacy && Array.IndexOf(YuzuCommands.Keyboard,id)<0) return false;
            var old = list[slot];
            if (Fixed(old.Key) || Fixed(key.Key)) return false;
            if (old.Equals(key)) return true;
            if (key.Key != KeyCode.None &&
                (Array.IndexOf(Keys,key.Key)<0 || map.ContainsKey(key)))
                return false;
            if (old.Key != KeyCode.None)
            {
                map.Remove(old);
                PlayerPrefs.SetInt(prefix+old,(int)YuzuCommand.Disabled);
                PlayerPrefs.DeleteKey(prefix+old+".slot");
            }
            // Only the first two columns stay visible when cleared.
            if (key.Key==KeyCode.None && slot>=2) list.RemoveAt(slot);
            else list[slot]=key;
            if (key.Key!=KeyCode.None)
            {
                map[key]=id;
            }
            // Remember the column for every alias even when loading a legacy, unordered binding.
            for (int i=0; i<list.Count; i++)
                if (list[i].Key!=KeyCode.None && !Fixed(list[i].Key))
                {
                    PlayerPrefs.SetInt(prefix+list[i],(int)id);
                    PlayerPrefs.SetInt(prefix+list[i]+".slot",i);
                }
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
