#include <windows.h>
#include <tlhelp32.h>
#include <iostream>
#include <string>

int main()
{
    if (IsShoesShopRunning())
    {
        std::cout << "ShoesShop работает." << std::endl;
        return 0;
    }
    else
    {
        std::cout << "Внимание: ShoesShop не запущен."
            << std::endl;
        return 1;
    }
}
bool IsShoesShopRunning()
{
    HANDLE snapshot = CreateToolhelp32Snapshot(
        TH32CS_SNAPPROCESS, 0);

    if (snapshot == INVALID_HANDLE_VALUE)
        return false;

    PROCESSENTRY32 process;
    process.dwSize = sizeof(PROCESSENTRY32);

    bool found = false;

    if (Process32First(snapshot, &process))
    {
        do
        {
            if (_stricmp(
                process.szExeFile,
                "ShoesShop.exe") == 0)
            {
                found = true;
                break;
            }
        } while (Process32Next(snapshot, &process));
    }

    CloseHandle(snapshot);
    return found;
}

