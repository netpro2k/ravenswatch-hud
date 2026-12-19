#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <metahost.h>
#include <wrl/client.h>
#include <filesystem>
#include <cstdio>

using Microsoft::WRL::ComPtr;
namespace fs = std::filesystem;
extern "C" IMAGE_DOS_HEADER __ImageBase;

// Ultimate ASI Loader calls InitializeASI after loading the plugin.
// Keep CLR startup and the editor's message loop off the game's main thread.
static HRESULT StartEditor(const fs::path& folder) {
    ComPtr<ICLRMetaHost> meta;
    ComPtr<ICLRRuntimeInfo> runtime;
    ComPtr<ICLRRuntimeHost> host;
    HRESULT hr = CLRCreateInstance(CLSID_CLRMetaHost, IID_PPV_ARGS(&meta));
    if (FAILED(hr)) return hr;
    hr = meta->GetRuntime(L"v4.0.30319", IID_PPV_ARGS(&runtime));
    if (FAILED(hr)) return hr;
    hr = runtime->GetInterface(CLSID_CLRRuntimeHost, IID_PPV_ARGS(&host));
    if (FAILED(hr)) return hr;
    hr = host->Start();
    if (FAILED(hr)) return hr;
    DWORD result = 0;
    return host->ExecuteInDefaultAppDomain((folder / L"RavenswatchHUD.dll").c_str(),
        L"RavenswatchHUD.Entry", L"Start", L"", &result);
}

static DWORD WINAPI LoadHud(void*) noexcept {
    try {
        wchar_t path[32768];
        auto length = GetModuleFileNameW(nullptr, path, ARRAYSIZE(path));
        if (!length || length >= ARRAYSIZE(path) ||
            _wcsicmp(fs::path(path).filename().c_str(), L"Ravenswatch.exe")) return 0;
        length = GetModuleFileNameW(reinterpret_cast<HMODULE>(&__ImageBase), path, ARRAYSIZE(path));
        if (!length || length >= ARRAYSIZE(path)) return 0;
        const auto folder = fs::path(path).parent_path();
        const auto hr = StartEditor(folder);
        if (FAILED(hr)) {
            FILE* log = nullptr;
            if (!_wfopen_s(&log, (folder / L"HUD.log").c_str(), L"w")) {
                fprintf(log, "Ravenswatch HUD startup failed (HRESULT 0x%08lX)\n", hr);
                fclose(log);
            }
        }
    } catch (...) { /* A plugin failure should leave the game playable. */ }
    return 0;
}

extern "C" __declspec(dllexport) void InitializeASI() {
    QueueUserWorkItem(LoadHud, nullptr, WT_EXECUTEDEFAULT);
}
