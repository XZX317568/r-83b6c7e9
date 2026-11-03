using System;
using System.Collections.Generic;
using System.IO;
using ProbablyStolen.Port;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;

public static class IOSInputSmoke
{
    private static readonly List<string> passed = new List<string>();
    private static PortContact C(int id, float x, TouchPhase phase) => new PortContact(id, new Vector2(x, 100), phase);
    private static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    public static void Run()
    {
        passed.Clear();
        try
        {
            var g = new PortGestureMachine();
            var f = g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 2);
            Require(!f.Down[0] && !f.Down[1], "Pending press leaked a click");
            f = g.Step(new[] { C(1, 100, TouchPhase.Ended) }, .1f, 2);
            Require(f.Down[0] && f.Held[0] && !f.Up[0], "Tap must emit Down alone");
            f = g.Step(Array.Empty<PortContact>(), .11f, 2);
            Require(f.Up[0] && !f.Down[0] && !f.Held[0], "Tap release must follow Down");
            passed.Add("tap-separated-down-up");
            g = new PortGestureMachine();
            g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 2);
            f = g.Step(new[] { C(1, 102, TouchPhase.Stationary) }, .41f, 2);
            Require(f.Down[1] && !f.Down[0] && !f.Held[0], "Long press leaked left click");
            f = g.Step(new[] { C(1, 102, TouchPhase.Ended) }, .5f, 2);
            Require(f.Up[1] && !f.Down[0], "Long press release leaked tap");
            passed.Add("long-press-no-left-click");
            g = new PortGestureMachine();
            g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 2);
            f = g.Step(new[] { C(1, 115, TouchPhase.Moved) }, .1f, 2);
            Require(!f.Down[0], "Threshold must use logical points");
            f = g.Step(new[] { C(1, 116, TouchPhase.Moved) }, .2f, 2);
            Require(f.Down[0] && f.Position.x == 100, "Drag down lost source item");
            f = g.Step(new[] { C(1, 140, TouchPhase.Ended) }, .3f, 2);
            Require(f.Held[0] && !f.Up[0] && f.Position.x == 140, "Final movement must precede release");
            f = g.Step(Array.Empty<PortContact>(), .31f, 2);
            Require(f.Up[0], "Drag must release");
            passed.Add("logical-drag-origin-and-end-order");
            g = new PortGestureMachine();
            g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 1);
            f = g.Step(new[] { C(1, 160, TouchPhase.Ended) }, .03f, 1);
            Require(f.Down[0] && f.Position.x == 100, "Fast swipe lost its source");
            f = g.Step(Array.Empty<PortContact>(), .04f, 1);
            Require(f.Held[0] && !f.Up[0] && f.Position.x == 160, "Fast swipe lost final movement");
            f = g.Step(Array.Empty<PortContact>(), .05f, 1);
            Require(f.Up[0], "Fast swipe stuck");
            passed.Add("fast-swipe-down-move-up");
            g = new PortGestureMachine();
            g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 1);
            g.Step(new[] { C(1, 100, TouchPhase.Ended) }, .03f, 1);
            f = g.Step(new[] { C(2, 200, TouchPhase.Began) }, .04f, 1);
            Require(f.Up[0] && !f.Down[0] && f.Position.x == 100, "Next touch displaced prior Up");
            f = g.Step(new[] { C(2, 200, TouchPhase.Ended) }, .05f, 1);
            Require(f.Down[0] && f.Position.x == 200, "Rapid second tap dropped");
            passed.Add("rapid-second-tap-retained");
            g = new PortGestureMachine();
            g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 1);
            g.Step(new[] { C(1, 130, TouchPhase.Moved) }, .1f, 1);
            f = g.Step(new[] { C(1, 130, TouchPhase.Moved), C(2, 200, TouchPhase.Began) }, .2f, 1);
            Require(f.Cancelled && !f.Held[0] && f.TwoFinger, "Dual gesture must cancel drag");
            f = g.Step(new[] { C(1, 140, TouchPhase.Moved), C(2, 230, TouchPhase.Moved) }, .3f, 1);
            Require(!f.Down[0] && f.Pan.x == 20 && f.Pinch == 20, "Dual delta mismatch");
            g.Step(new[] { C(1, 140, TouchPhase.Stationary) }, .4f, 1);
            f = g.Step(new[] { C(1, 140, TouchPhase.Stationary) }, 1, 1);
            Require(!f.Down[0] && !f.Down[1], "Remaining finger must stay blocked");
            passed.Add("dual-cancels-and-blocks-remaining-finger");
            foreach (bool explicitCancel in new[] { true, false })
            {
                g = new PortGestureMachine();
                g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 1);
                g.Step(new[] { C(1, 130, TouchPhase.Moved) }, .1f, 1);
                if (explicitCancel) g.Cancel();
                f = g.Step(new[] { C(1, 130, explicitCancel ? TouchPhase.Stationary : TouchPhase.Canceled) }, .2f, 1);
                Require(f.Cancelled && !f.Held[0] && !f.Down[0], "Cancel failed");
            }
            passed.Add("focus-and-touch-cancel-clear-held-state");
            g = new PortGestureMachine { RequiresLeftHold = position => position.x == 100 };
            f = g.Step(new[] { C(1, 100, TouchPhase.Began) }, 0, 1);
            Require(f.Down[0] && !f.Down[1], "Explicit hold control did not begin left hold");
            f = g.Step(new[] { C(1, 100, TouchPhase.Stationary) }, .6f, 1);
            Require(f.Held[0] && !f.Down[1] && !f.Held[1], "Hold confirmation became a right click");
            g.Cancel();
            f = g.Step(new[] { C(1, 100, TouchPhase.Stationary) }, .7f, 1);
            Require(f.Cancelled && f.Up[0] && !f.Held[0], "Explicit hold cancellation failed");
            g.Step(Array.Empty<PortContact>(), .8f, 1);
            g.Step(new[] { C(2, 200, TouchPhase.Began) }, .9f, 1);
            g.Step(new[] { C(2, 200, TouchPhase.Ended) }, 1f, 1);
            f = g.Step(new[] { C(3, 100, TouchPhase.Began) }, 1.1f, 1);
            Require(f.Up[0] && !f.Down[0], "Rapid hold overlapped previous tap release");
            f = g.Step(new[] { C(3, 100, TouchPhase.Stationary) }, 1.2f, 1);
            Require(f.Down[0] && f.Held[0], "Rapid hold target lost hold semantics");
            f = g.Step(new[] { C(3, 100, TouchPhase.Ended) }, 1.8f, 1);
            Require(f.Held[0] && !f.Down[1], "Hold end lost ordered release");
            f = g.Step(Array.Empty<PortContact>(), 1.9f, 1);
            Require(f.Up[0], "Hold did not release");
            passed.Add("explicit-left-hold-confirm-cancel-and-rapid-start");
            System.IO.Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/input-smoke.json", JsonConvert.SerializeObject(new { passed, productionPlayerVerified = false }, Formatting.Indented));
            Debug.Log("[iOSPort] Input state machine: " + passed.Count + " groups passed");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
        }
    }
}

