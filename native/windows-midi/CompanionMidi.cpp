#include <Windows.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Foundation.Collections.h>
#include <winrt/Windows.ApplicationModel.h>
#include <winrt/Windows.Storage.h>
#include <winrt/Windows.Devices.Midi2.h>
#include <winrt/Windows.Devices.Midi2.Transports.Loopback.h>

using namespace winrt::Windows::Devices::Midi2;
using namespace winrt::Windows::Devices::Midi2::Transports::Loopback;
static bool created = false;

// Called on a dedicated MTA worker, independently of the MIDI session apartment.
struct package_apartment {
    package_apartment() { winrt::init_apartment(winrt::apartment_type::multi_threaded); }
    ~package_apartment() { winrt::uninit_apartment(); }
};
extern "C" __declspec(dllexport) int __cdecl MC_LocalData(wchar_t* path, int capacity) noexcept {
    try {
        package_apartment apartment;
        auto folder = winrt::Windows::Storage::ApplicationData::Current().LocalFolder().Path();
        if (folder.size() >= static_cast<unsigned>(capacity)) return HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER);
        wcscpy_s(path, capacity, folder.c_str()); return 0;
    } catch (winrt::hresult_error const& e) { return e.code().value; }
    catch (...) { return E_FAIL; }
}
extern "C" __declspec(dllexport) int __cdecl MC_Startup(int action, int* state) noexcept {
    try {
        package_apartment apartment;
        auto task = winrt::Windows::ApplicationModel::StartupTask::GetAsync(L"DeluxeMikroManagerStartup").get();
        if (action == 1) task.RequestEnableAsync().get();
        else if (action == 2) task.Disable();
        *state = static_cast<int>(task.State()); return 0;
    } catch (winrt::hresult_error const& e) { return e.code().value; }
    catch (...) { return E_FAIL; }
}
static DWORD ownerThread = 0;
static HANDLE ownerMutex = nullptr;
static void release_owner() noexcept {
    if (ownerMutex) { ReleaseMutex(ownerMutex); CloseHandle(ownerMutex); ownerMutex = nullptr; }
}

extern "C" __declspec(dllexport) int __cdecl MC_Create(wchar_t* error, int capacity) noexcept {
    try {
        if (created) return 0;
        ownerMutex = CreateMutexW(nullptr, FALSE, L"Local\\MaschineCompanionMidiOwner");
        if (!ownerMutex) winrt::throw_last_error();
        DWORD wait = WaitForSingleObject(ownerMutex, 0);
        if (wait != WAIT_OBJECT_0 && wait != WAIT_ABANDONED) {
            CloseHandle(ownerMutex); ownerMutex = nullptr;
            winrt::throw_hresult(HRESULT_FROM_WIN32(ERROR_BUSY));
        }
        winrt::init_apartment(winrt::apartment_type::single_threaded);
        ownerThread = GetCurrentThreadId();
        if (!MidiApi::EnsureServiceAvailable() || !MidiLoopbackManager::IsTransportAvailable())
            winrt::throw_hresult(HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED));
        // The service owns this transient cable. Reuse it across app restarts
        // so DAWs can keep their open WinMM handles. Only legacy names need migration.
        for (auto const& entry : MidiLoopbackManager::GetActiveLoopbackEntries()) {
            if (entry.EndpointA().EndpointDeviceId() == L"\\\\?\\swd#midisrv#midiu_loop_a_maschine-companion-native-a#{e7cce071-3c03-423f-88d3-f1045d02552b}" &&
                entry.EndpointB().EndpointDeviceId() == L"\\\\?\\swd#midisrv#midiu_loop_b_maschine-companion-native-b#{e7cce071-3c03-423f-88d3-f1045d02552b}") {
                if (entry.EndpointA().Name() == L"Deluxe Mikro Manager Send" &&
                    entry.EndpointB().Name() == L"Deluxe Mikro Manager") {
                    created = true; return 0;
                }
                if (!MidiLoopbackManager::RemoveTransientLoopback(MidiLoopbackRemovalConfig(entry.AssociationId())).Success())
                    winrt::throw_hresult(E_FAIL);
                break;
            }
        }
        MidiLoopbackEndpointDefinition a, b;
        a.Name(L"Deluxe Mikro Manager Send"); a.UniqueId(L"maschine-companion-native-a");
        b.Name(L"Deluxe Mikro Manager"); b.UniqueId(L"maschine-companion-native-b");
        auto response = MidiLoopbackManager::CreateTransientLoopback(MidiLoopbackCreationConfig(a, b));
        if (!response.Success()) {
            wcsncpy_s(error, capacity, response.ErrorMessage().c_str(), _TRUNCATE);
            winrt::uninit_apartment(); ownerThread = 0; release_owner(); return 1;
        }
        created = true; return 0;
    } catch (winrt::hresult_error const& e) {
        wcsncpy_s(error, capacity, e.message().c_str(), _TRUNCATE);
        if (ownerThread) { winrt::uninit_apartment(); ownerThread = 0; }
        release_owner();
        return e.code().value;
    } catch (...) {
        if (ownerThread) { winrt::uninit_apartment(); ownerThread = 0; }
        release_owner();
        return -1;
    }
}
extern "C" __declspec(dllexport) int __cdecl MC_Close() noexcept {
    if (!created) return 0;
    if (GetCurrentThreadId() != ownerThread) return -2;
    try {
        // Close our session, leaving the cable available until the MIDI service
        // restarts. Nothing is written to the service's persistent configuration.
        created = false; winrt::uninit_apartment(); ownerThread = 0; release_owner(); return 0;
    } catch (...) { return -1; }
}
