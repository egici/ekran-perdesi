import Foundation
import ServiceManagement

/// "Girişte başlat" özelliğini SMAppService ile yönetir (macOS 13+).
/// Not: Yalnızca düzgün paketlenmiş bir .app içinde tam çalışır; `swift run` ile
/// çalıştırıldığında kayıt başarısız olabilir (sessizce yok sayılır).
enum LoginItem {
    static var isEnabled: Bool {
        if #available(macOS 13.0, *) {
            return SMAppService.mainApp.status == .enabled
        }
        return false
    }

    static func setEnabled(_ enabled: Bool) {
        guard #available(macOS 13.0, *) else { return }
        do {
            if enabled {
                try SMAppService.mainApp.register()
            } else {
                try SMAppService.mainApp.unregister()
            }
        } catch {
            // Paketlenmemiş çalıştırmada veya izin yoksa sessizce geç.
        }
    }
}
