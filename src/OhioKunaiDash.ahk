#Requires AutoHotkey v2.0
#SingleInstance Force
#Warn
Persistent

; Ohio Kunai Dash Assistant v1.0
; Local keyboard/mouse automation. No game memory access or injection.

global AppTitle := "Ohio Kunai Dash Assistant"
global ConfigPath := A_ScriptDir "\settings.ini"
global dashSlot := IniRead(ConfigPath, "Settings", "KunaiSlot", "3")
global dashDelay := IniRead(ConfigPath, "Settings", "DelayMs", "80")
global hotkeyName := IniRead(ConfigPath, "Settings", "Hotkey", "q")
global isEnabled := IniRead(ConfigPath, "Settings", "Enabled", "1") = "1"
global previousSlot := "1"
global macroBusy := false
global registeredHotkey := ""

; Only react while the Roblox client is focused.
#HotIf WinActive("ahk_exe RobloxPlayerBeta.exe")
~1::TrackSlot("1")
~2::TrackSlot("2")
~3::TrackSlot("3")
~4::TrackSlot("4")
~5::TrackSlot("5")
~6::TrackSlot("6")
~7::TrackSlot("7")
~8::TrackSlot("8")
~9::TrackSlot("9")
#HotIf

; Build a compact settings window.
guiMain := Gui("+AlwaysOnTop +MinSize420x360", AppTitle)
guiMain.BackColor := "171923"
guiMain.SetFont("s10 cE8EAF0", "Segoe UI")
guiMain.AddText("x22 y18 w370 h30 cFFFFFF s16", "Ohio Kunai Dash Assistant")
guiMain.AddText("x22 y50 w370 h22 cAAB0C0", "Быстрые настройки переключения слота")

guiMain.AddText("x22 y94 w150 h22 cD7DAE3", "Слот с Kunai")
slotList := guiMain.AddDropDownList("x22 y118 w170 Choose" dashSlot, ["1","2","3","4","5","6","7","8","9"])

guiMain.AddText("x220 y94 w150 h22 cD7DAE3", "Задержка (мс)")
delayEdit := guiMain.AddEdit("x220 y118 w170 h28 Number", dashDelay)

guiMain.AddText("x22 y166 w150 h22 cD7DAE3", "Горячая клавиша")
hotkeyEdit := guiMain.AddHotkey("x22 y190 w170 h28", hotkeyName)

enabledCheck := guiMain.AddCheckBox("x220 y194 w170 h24 cD7DAE3", "Макрос включён")
enabledCheck.Value := isEnabled ? 1 : 0

statusText := guiMain.AddText("x22 y240 w370 h24 c8E9BFF", "Статус: готов")
saveButton := guiMain.AddButton("x22 y282 w170 h38", "Сохранить настройки")
toggleButton := guiMain.AddButton("x220 y282 w170 h38", isEnabled ? "Выключить" : "Включить")

guiMain.AddText("x22 y332 w370 h28 c8D93A5 s8", "Работает только когда окно Roblox активно. Esc закрывает окно.")

saveButton.OnEvent("Click", SaveSettings)
toggleButton.OnEvent("Click", ToggleEnabled)
enabledCheck.OnEvent("Click", (*) => ApplyEnabled())
guiMain.OnEvent("Close", (*) => ExitApp())
guiMain.Show("w420 h380")

RegisterDashHotkey()

TrackSlot(slot) {
    global previousSlot, macroBusy
    if !macroBusy
        previousSlot := slot
}

DashMacro(*) {
    global isEnabled, dashSlot, dashDelay, previousSlot, macroBusy, statusText
    if !isEnabled || !WinActive("ahk_exe RobloxPlayerBeta.exe") || macroBusy
        return

    macroBusy := true
    try {
        SendInput(dashSlot)
        Sleep(Integer(dashDelay))
        Click()
        Sleep(35)
        SendInput(previousSlot)
        statusText.Text := "Статус: действие выполнено"
    } finally {
        macroBusy := false
    }
}

SaveSettings(*) {
    global dashSlot, dashDelay, hotkeyName, slotList, delayEdit, hotkeyEdit, enabledCheck
    global ConfigPath, statusText, isEnabled

    newDelay := Trim(delayEdit.Value)
    if !RegExMatch(newDelay, "^\d{1,4}$") || Integer(newDelay) < 0 || Integer(newDelay) > 2000 {
        statusText.Text := "Ошибка: задержка должна быть 0–2000 мс"
        return
    }

    dashSlot := slotList.Text
    dashDelay := newDelay
    hotkeyName := hotkeyEdit.Value
    isEnabled := enabledCheck.Value = 1

    try {
        RegisterDashHotkey()
        IniWrite(dashSlot, ConfigPath, "Settings", "KunaiSlot")
        IniWrite(dashDelay, ConfigPath, "Settings", "DelayMs")
        IniWrite(hotkeyName, ConfigPath, "Settings", "Hotkey")
        IniWrite(isEnabled ? "1" : "0", ConfigPath, "Settings", "Enabled")
        statusText.Text := "Статус: настройки сохранены"
    } catch as err {
        statusText.Text := "Ошибка горячей клавиши: " err.Message
    }
}

RegisterDashHotkey() {
    global registeredHotkey, hotkeyName
    if (registeredHotkey != "") {
        try Hotkey(registeredHotkey, "Off")
    }
    if (Trim(hotkeyName) = "")
        throw Error("Укажи горячую клавишу")
    Hotkey(hotkeyName, DashMacro, "On")
    registeredHotkey := hotkeyName
}

ToggleEnabled(*) {
    global isEnabled, enabledCheck, toggleButton
    isEnabled := !isEnabled
    enabledCheck.Value := isEnabled ? 1 : 0
    toggleButton.Text := isEnabled ? "Выключить" : "Включить"
    ApplyEnabled()
}

ApplyEnabled() {
    global isEnabled, enabledCheck, toggleButton, statusText
    isEnabled := enabledCheck.Value = 1
    toggleButton.Text := isEnabled ? "Выключить" : "Включить"
    statusText.Text := isEnabled ? "Статус: макрос включён" : "Статус: макрос выключен"
}
