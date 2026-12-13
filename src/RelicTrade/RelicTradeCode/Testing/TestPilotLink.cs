#if TEST_BUILD
using System.Reflection;
using System.Text.Json;
using Godot;
using RelicTrade.Diagnostics;

namespace RelicTrade.Testing;

/// <summary>
/// Optional link to TestPilot's in-game bridge (Sts2Bridge.dll).
///
/// Deliberately reflection-based and reference-free: a TEST_BUILD without the bridge still
/// loads and plays normally, it only logs that the link is unavailable. The bridge is a dev
/// tool, so RelicTrade must never take a compile-time or manifest dependency on it.
/// Resolution is retried on every call until Sts2Bridge shows up in the AppDomain, which
/// covers any mod load order.
/// </summary>
internal static class TestPilotLink
{
    private const string BridgeAssemblyName = "Sts2Bridge";
    private const string ApiTypeName = "TestPilot.Api";

    private static bool _resolved;
    private static bool _available;
    private static bool _failureLogged;
    private static MethodInfo? _register;
    private static MethodInfo? _registerState;
    private static int _registrationCount;
    private static readonly HashSet<string> LoggedIds = new(StringComparer.Ordinal);

    internal static bool Available
    {
        get
        {
            Resolve();
            return _available;
        }
    }

    internal static int RegistrationCount => _registrationCount;

    /// <summary>Register one UI node as a stable, testable target (no-op without the bridge).</summary>
    internal static void Register(Node? node, string id, string kind, object? data = null)
    {
        if (node == null || string.IsNullOrWhiteSpace(id)) return;
        if (!Resolve()) return;

        try
        {
            var json = data == null ? null : JsonSerializer.Serialize(data);
            _register!.Invoke(null, new object?[] { node, id, kind, json });
            _registrationCount++;
            // The window rebuilds on every state change; log each id once, not every rebuild.
            if (LoggedIds.Add(id))
                RestSiteTestLog.Event("testpilot_register", new { id, kind });
        }
        catch (Exception ex)
        {
            Fail("Register", ex);
        }
    }

    /// <summary>Expose a one-line JSON state snapshot through `query states`.</summary>
    internal static void RegisterState(string modId, Func<string> describe)
    {
        if (!Resolve()) return;

        try
        {
            _registerState!.Invoke(null, new object?[] { modId, describe });
            RestSiteTestLog.Event("testpilot_state_registered", new { modId });
        }
        catch (Exception ex)
        {
            Fail("RegisterState", ex);
        }
    }

    private static bool Resolve()
    {
        if (_resolved) return _available;

        try
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate => candidate.GetName().Name == BridgeAssemblyName);
            if (assembly == null) return false; // not loaded yet; try again next call

            var api = assembly.GetType(ApiTypeName, throwOnError: false);
            if (api == null)
            {
                _resolved = true;
                _available = false;
                return false;
            }

            _register = api.GetMethod(
                "Register",
                new[] { typeof(Node), typeof(string), typeof(string), typeof(string) });
            _registerState = api.GetMethod(
                "RegisterState",
                new[] { typeof(string), typeof(Func<string>) });

            _resolved = true;
            _available = _register != null && _registerState != null;
            RestSiteTestLog.Event("testpilot_link", new { available = _available });
            return _available;
        }
        catch (Exception ex)
        {
            _resolved = true;
            _available = false;
            Fail("Resolve", ex);
            return false;
        }
    }

    private static void Fail(string where, Exception ex)
    {
        if (_failureLogged) return;
        _failureLogged = true;
        ErrorReport.Write("TestPilotLink." + where, ex);
    }
}
#endif
