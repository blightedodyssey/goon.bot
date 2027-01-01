using System.Text;
using UnityEngine;

namespace Gutrot
{
    /// <summary>Small top-left readout for the grey room: speed, act, held, last hit and frame time.</summary>
    public sealed class GreyReadout : MonoBehaviour
    {
        readonly StringBuilder _sb = new StringBuilder(320);
        Ring _ring;
        DungeonEye _eye;
        GUIStyle _style, _shadow;
        string _text = "";
        float _in, _ms = 16.7f, _actT;
        int _lastAct = -1;

        public void Bind(Ring ring, DungeonEye eye) { _ring = ring; _eye = eye; }

        void Update()
        {
            if (_ring == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _ms = Mathf.Lerp(_ms, dt * 1000f, 0.12f);
            Hero h = _ring.Hero;
            int act = (int)h.Act;
            if (act != _lastAct) { _lastAct = act; _actT = 0f; }
            else _actT += dt;
            _in -= dt;
            if (_in > 0f) return;
            _in = 0.1f;
            _sb.Clear();
            _sb.Append("speed ").Append(h.V.magnitude.ToString("0.00")).Append(" m/s\n");
            _sb.Append("act ").Append(h.Act).Append("  time ").Append(_actT.ToString("0.00")).Append(" s\n");
            _sb.Append("held ").Append(h.Hand).Append("  mouth ").Append(h.Gullet == Gullet.Empty ? "nothing" : h.Gullet.ToString());
            _sb.Append("  [A ").Append(h.A).Append("  B ").Append(h.B).Append("]\n");
            _sb.Append("last hit: ");
            if (_ring.LastHitWho < 0 && _ring.LastHitDamage == 0) _sb.Append("none");
            else
            {
                string who = _ring.LastHitWho >= 0 && _ring.LastHitWho < _ring.FoeN ? Grey.Name(_ring.Foes[_ring.LastHitWho].Kind) : "unknown";
                if (!_ring.LastHitFromHero) _sb.Append("on him by ");
                _sb.Append(who).Append("  dmg ").Append(_ring.LastHitDamage).Append("  dist ").Append(_ring.LastHitDist.ToString("0.00")).Append(" m");
            }
            _sb.Append('\n');
            _sb.Append("frame ").Append(_ms.ToString("0.0")).Append(" ms  cam ").Append(_eye != null ? _eye.NowSize.ToString("0.0") : "7.2").Append('\n');
            _sb.Append("F1 boxes/cards  F2 roller  F3 nurse  F4 hinge  F5 clear  F6 camera  R restart");
            _text = _sb.ToString();
        }

        void OnGUI()
        {
            if (_text.Length == 0) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontSize = 12, wordWrap = false, richText = false };
                _style.normal.textColor = Look.Butter;
                _shadow = new GUIStyle(_style);
                _shadow.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            }
            var r = new Rect(10f, 8f, 760f, 150f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), _text, _shadow);
            GUI.Label(r, _text, _style);
        }
    }
}
