// Source for apps/web/data/software-catalog.json. Edit here, then: node scripts/generate-catalog.mjs apps/web/data/software-catalog.json
import fs from 'fs';
const V = '2026-12-03';
const apps = [];
// d(appId, name, desc, cat[], occ[], lic, licName, platforms, install, website, extra)
function d(appId, name, publisher, description, category, occupations, license, install, links, extra = {}) {
  apps.push({
    appId, name, publisher, description,
    resourceType: extra.resourceType ?? 'desktop_app',
    category, occupations, license,
    platforms: extra.platforms ?? ['windows'],
    install,
    links,
    capabilities: { portable: extra.portable ?? false, backupConfig: false, restoreConfig: false },
    requiresAccount: extra.requiresAccount ?? false,
    metadata: { verifiedAt: V, verificationSource: extra.vs ?? (install.supportedByAgent ? 'winget-pkgs manifest: id, scope và elevation đã kiểm tra' : install.method === 'winget' ? 'winget-pkgs (package id tồn tại; scope/quyền chưa kiểm tra)' : 'official website'), ...(extra.status ? { status: extra.status } : {}) },
    ...(extra.alternatives ? { alternatives: extra.alternatives } : {}),
  });
}
const L = (type, licenseName, notes, costModel) => ({ type, ...(licenseName ? { licenseName } : {}), ...(costModel ? { costModel } : {}), notes: notes ?? 'Kiểm tra điều khoản tại nhà phát hành' });
const W = (packageId, requiresAdmin, supportedByAgent = false, scope) => ({ supportedByAgent, method: 'winget', packageId, requiresAdmin, ...(scope ? { scope } : {}), ...(supportedByAgent ? { testStatus: 'pending_clean_windows_test' } : {}) });
const M = (method = 'manual') => ({ supportedByAgent: false, method });
const web = (url) => ({ officialWebsite: url });
const win = { platforms: ['windows'] };
const all = ['windows', 'macos', 'linux'];

// ---- M1 agent-supported set (spec §11 Phần C) ----
d('7zip', '7-Zip', 'Igor Pavlov', 'Công cụ nén và giải nén tệp (7z, zip, rar…).', ['file_management', 'utility'], ['office', 'it'], L('open_source', 'GNU LGPL (+ unRAR restriction)'), W('7zip.7zip', true, true), web('https://www.7-zip.org/'), { portable: true });
d('vlc', 'VLC media player', 'VideoLAN', 'Trình phát đa phương tiện mã nguồn mở.', ['media'], ['office', 'graphics'], L('open_source', 'GNU GPL v2'), W('VideoLAN.VLC', true, true), web('https://www.videolan.org/vlc/'), { platforms: all, portable: true });
d('notepadplusplus', 'Notepad++', 'Don Ho', 'Trình soạn thảo văn bản/mã nguồn nhẹ.', ['productivity', 'development'], ['office', 'it'], L('open_source', 'GNU GPL v3'), W('Notepad++.Notepad++', true, true), web('https://notepad-plus-plus.org/'), { portable: true });
d('vscode', 'Visual Studio Code', 'Microsoft', 'Trình soạn thảo mã nguồn đa ngôn ngữ.', ['development'], ['it', 'design'], L('free', 'Microsoft Software License (bản build); mã nguồn MIT'), W('Microsoft.VisualStudioCode', false, true, 'user'), web('https://code.visualstudio.com/'), { platforms: all });
d('git', 'Git', 'Git SCM', 'Hệ thống quản lý phiên bản phân tán.', ['development'], ['it'], L('open_source', 'GNU GPL v2'), W('Git.Git', false, true, 'user'), web('https://git-scm.com/'), { platforms: all });
d('sharex', 'ShareX', 'ShareX Team', 'Chụp/quay màn hình và chia sẻ.', ['productivity', 'utility'], ['office', 'design'], L('open_source', 'GNU GPL v3'), W('ShareX.ShareX', false, true, 'user'), web('https://getsharex.com/'), { portable: true });
d('everything', 'Everything', 'voidtools', 'Tìm kiếm tệp tức thì theo tên.', ['file_management', 'utility'], ['office', 'it'], L('free', 'Freeware (voidtools)'), W('voidtools.Everything', true, true), web('https://www.voidtools.com/'), { portable: true });
d('powertoys', 'PowerToys', 'Microsoft', 'Bộ tiện ích tăng năng suất cho Windows.', ['utility', 'system'], ['office', 'it'], L('open_source', 'MIT'), W('Microsoft.PowerToys', false, true, 'user'), web('https://learn.microsoft.com/windows/powertoys/'), { resourceType: 'system_utility', vs: 'winget-pkgs manifest: có bản cài scope user; cần xác minh trên Windows sạch' });

// ---- Office ----
d('libreoffice', 'LibreOffice', 'The Document Foundation', 'Bộ ứng dụng văn phòng mã nguồn mở.', ['office'], ['office'], L('open_source', 'MPL 2.0'), W('TheDocumentFoundation.LibreOffice', true), web('https://www.libreoffice.org/'), { platforms: all });
d('microsoft-365', 'Microsoft 365', 'Microsoft', 'Word, Excel, PowerPoint, Outlook… (thuê bao).', ['office'], ['office'], L('paid', 'Proprietary', 'Cần thuê bao Microsoft 365. Kiểm tra giá tại nhà phát hành.', 'subscription'), W('Microsoft.Office', true), web('https://www.microsoft.com/microsoft-365'), { requiresAccount: true, alternatives: ['libreoffice', 'wps-office'] });
d('wps-office', 'WPS Office', 'Kingsoft', 'Bộ văn phòng tương thích định dạng Microsoft Office.', ['office'], ['office'], L('freemium', 'Proprietary', 'Bản miễn phí có quảng cáo; tính năng nâng cao trả phí.', 'freemium'), W('Kingsoft.WPSOffice', true), web('https://www.wps.com/'));
d('adobe-acrobat-reader', 'Adobe Acrobat Reader', 'Adobe', 'Đọc, ký và chú thích PDF.', ['office', 'pdf'], ['office'], L('free', 'Proprietary', 'Reader miễn phí; Acrobat Pro trả phí.'), W('Adobe.Acrobat.Reader.64-bit', true), web('https://www.adobe.com/acrobat/pdf-reader.html'));
d('foxit-pdf-reader', 'Foxit PDF Reader', 'Foxit', 'Trình đọc PDF nhẹ.', ['office', 'pdf'], ['office'], L('free', 'Proprietary'), W('Foxit.FoxitReader', true), web('https://www.foxit.com/pdf-reader/'));
d('sumatrapdf', 'SumatraPDF', 'Krzysztof Kowalczyk', 'Trình đọc PDF/ePub siêu nhẹ.', ['office', 'pdf'], ['office'], L('open_source', 'GNU GPL v3'), W('SumatraPDF.SumatraPDF', false), web('https://www.sumatrapdfreader.org/'), { portable: true });
d('obsidian', 'Obsidian', 'Dynalist Inc.', 'Ghi chú Markdown cục bộ.', ['productivity'], ['office', 'it'], L('freemium', 'Proprietary', 'Miễn phí cá nhân; Sync/Publish trả phí.', 'freemium'), W('Obsidian.Obsidian', false), web('https://obsidian.md/'), { platforms: all });
d('notion', 'Notion', 'Notion Labs', 'Không gian làm việc ghi chú, wiki, dự án.', ['productivity'], ['office', 'design'], L('freemium', 'Proprietary', undefined, 'freemium'), W('Notion.Notion', false), web('https://www.notion.com/'), { requiresAccount: true });
d('unikey', 'UniKey', 'Phạm Kim Long', 'Bộ gõ tiếng Việt.', ['utility', 'language'], ['office'], L('open_source', 'GNU GPL'), M('official_installer'), web('https://www.unikey.org/'), { portable: true, vs: 'official website (chưa có package WinGet chính thức được xác minh)' });
d('ditto', 'Ditto', 'Ditto', 'Quản lý lịch sử clipboard.', ['utility'], ['office', 'it'], L('open_source', 'GNU GPL v3'), W('Ditto.Ditto', true), web('https://ditto-cp.sourceforge.io/'), { portable: true });
d('google-drive', 'Google Drive for desktop', 'Google', 'Đồng bộ Google Drive với máy tính.', ['cloud_storage'], ['office'], L('freemium', 'Proprietary', '15 GB miễn phí; dung lượng thêm trả phí.', 'freemium'), W('Google.GoogleDrive', true), web('https://www.google.com/drive/download/'), { requiresAccount: true });
d('onedrive', 'OneDrive', 'Microsoft', 'Lưu trữ đám mây của Microsoft.', ['cloud_storage'], ['office'], L('freemium', 'Proprietary', undefined, 'freemium'), W('Microsoft.OneDrive', false), web('https://www.microsoft.com/microsoft-365/onedrive/download'), { requiresAccount: true });
d('zalo', 'Zalo PC', 'VNG', 'Nhắn tin và gọi điện phổ biến tại Việt Nam.', ['communication'], ['office'], L('free', 'Proprietary'), W('VNGCorp.Zalo', false), web('https://zalo.me/pc'), { requiresAccount: true });
d('telegram', 'Telegram Desktop', 'Telegram', 'Ứng dụng nhắn tin.', ['communication'], ['office', 'it'], L('open_source', 'GNU GPL v3', 'Ứng dụng miễn phí; Telegram Premium trả phí.'), W('Telegram.TelegramDesktop', false), web('https://desktop.telegram.org/'), { platforms: all, requiresAccount: true });
d('zoom', 'Zoom Workplace', 'Zoom', 'Họp trực tuyến.', ['communication'], ['office'], L('freemium', 'Proprietary', 'Gói miễn phí giới hạn thời lượng họp.', 'freemium'), W('Zoom.Zoom', false), web('https://zoom.us/download'), { requiresAccount: true });
d('microsoft-teams', 'Microsoft Teams', 'Microsoft', 'Họp, chat và cộng tác.', ['communication'], ['office'], L('freemium', 'Proprietary', undefined, 'freemium'), W('Microsoft.Teams', false), web('https://www.microsoft.com/microsoft-teams/download-app'), { requiresAccount: true });

// ---- Design / Graphics ----
d('figma', 'Figma', 'Figma', 'Thiết kế giao diện cộng tác (bản desktop).', ['design'], ['design'], L('freemium', 'Proprietary', undefined, 'freemium'), W('Figma.Figma', false), web('https://www.figma.com/downloads/'), { requiresAccount: true });
d('canva', 'Canva', 'Canva', 'Thiết kế đồ họa nhanh.', ['design'], ['design', 'office'], L('freemium', 'Proprietary', 'Canva Pro trả phí.', 'freemium'), W('Canva.Canva', false), web('https://www.canva.com/download/windows/'), { requiresAccount: true });
d('gimp', 'GIMP', 'The GIMP Team', 'Chỉnh sửa ảnh raster mã nguồn mở.', ['graphics', 'design'], ['design', 'graphics'], L('open_source', 'GNU GPL v3'), W('GIMP.GIMP.3', true), web('https://www.gimp.org/'), { platforms: all });
d('krita', 'Krita', 'KDE', 'Vẽ kỹ thuật số và minh họa.', ['graphics', 'design'], ['design', 'graphics'], L('open_source', 'GNU GPL v3'), W('KDE.Krita', true), web('https://krita.org/'), { platforms: all });
d('inkscape', 'Inkscape', 'Inkscape Project', 'Thiết kế đồ họa vector.', ['graphics', 'design'], ['design', 'graphics'], L('open_source', 'GNU GPL v3'), W('Inkscape.Inkscape', true), web('https://inkscape.org/'), { platforms: all });
d('blender', 'Blender', 'Blender Foundation', 'Dựng hình 3D, animation, render.', ['graphics', '3d'], ['design', 'graphics'], L('open_source', 'GNU GPL'), W('BlenderFoundation.Blender', true), web('https://www.blender.org/'), { platforms: all, portable: true });
d('paint-net', 'Paint.NET', 'dotPDN', 'Chỉnh sửa ảnh đơn giản cho Windows.', ['graphics'], ['design', 'office'], L('free', 'Freeware', 'Bản Microsoft Store trả phí (ủng hộ tác giả).'), W('dotPDN.PaintDotNet', true), web('https://www.getpaint.net/'));
d('photoshop', 'Adobe Photoshop', 'Adobe', 'Chỉnh sửa ảnh chuyên nghiệp.', ['graphics'], ['graphics', 'design'], L('paid', 'Proprietary', 'Thuê bao Adobe Creative Cloud. Kiểm tra giá tại nhà phát hành.', 'subscription'), M('official_installer'), web('https://www.adobe.com/products/photoshop.html'), { requiresAccount: true, alternatives: ['gimp', 'krita'] });
d('illustrator', 'Adobe Illustrator', 'Adobe', 'Thiết kế vector chuyên nghiệp.', ['graphics'], ['graphics', 'design'], L('paid', 'Proprietary', 'Thuê bao Adobe Creative Cloud.', 'subscription'), M('official_installer'), web('https://www.adobe.com/products/illustrator.html'), { requiresAccount: true, alternatives: ['inkscape'] });
d('lightroom', 'Adobe Lightroom', 'Adobe', 'Quản lý và hậu kỳ ảnh.', ['graphics'], ['graphics'], L('paid', 'Proprietary', 'Thuê bao Adobe Creative Cloud.', 'subscription'), M('official_installer'), web('https://www.adobe.com/products/photoshop-lightroom.html'), { requiresAccount: true });
d('premiere-pro', 'Adobe Premiere Pro', 'Adobe', 'Dựng video chuyên nghiệp.', ['video'], ['graphics'], L('paid', 'Proprietary', 'Thuê bao Adobe Creative Cloud.', 'subscription'), M('official_installer'), web('https://www.adobe.com/products/premiere.html'), { requiresAccount: true, alternatives: ['davinci-resolve'] });
d('after-effects', 'Adobe After Effects', 'Adobe', 'Hiệu ứng hình ảnh và motion graphics.', ['video'], ['graphics'], L('trial', 'Proprietary', 'Có bản dùng thử; sau đó cần thuê bao.', 'subscription'), M('official_installer'), web('https://www.adobe.com/products/aftereffects.html'), { requiresAccount: true });
d('davinci-resolve', 'DaVinci Resolve', 'Blackmagic Design', 'Dựng phim, chỉnh màu, VFX.', ['video'], ['graphics'], L('freemium', 'Proprietary', 'Bản miễn phí; DaVinci Resolve Studio trả phí một lần.', 'one_time'), M('official_installer'), web('https://www.blackmagicdesign.com/products/davinciresolve'), { vs: 'official website (không có package WinGet chính thức)' });
d('audacity', 'Audacity', 'Audacity Team', 'Ghi âm và chỉnh sửa âm thanh.', ['audio'], ['graphics', 'office'], L('open_source', 'GNU GPL v3'), W('Audacity.Audacity', true), web('https://www.audacityteam.org/'), { platforms: all });
d('obs-studio', 'OBS Studio', 'OBS Project', 'Quay màn hình và livestream.', ['video'], ['graphics', 'it'], L('open_source', 'GNU GPL v2'), W('OBSProject.OBSStudio', true), web('https://obsproject.com/'), { platforms: all });
d('handbrake', 'HandBrake', 'HandBrake Team', 'Chuyển đổi định dạng video.', ['video'], ['graphics'], L('open_source', 'GNU GPL v2'), W('HandBrake.HandBrake', true), web('https://handbrake.fr/'), { platforms: all });
d('ffmpeg', 'FFmpeg', 'FFmpeg (build: Gyan)', 'Bộ công cụ dòng lệnh xử lý audio/video.', ['video', 'development'], ['graphics', 'it'], L('open_source', 'GNU LGPL/GPL'), W('Gyan.FFmpeg', false), web('https://ffmpeg.org/'), { platforms: all, portable: true });

// ---- IT ----
d('visual-studio-community', 'Visual Studio Community 2022', 'Microsoft', 'IDE đầy đủ cho .NET/C++.', ['development'], ['it'], L('free', 'Proprietary', 'Miễn phí cho cá nhân/nhóm nhỏ theo điều khoản; Professional/Enterprise trả phí.'), W('Microsoft.VisualStudio.2022.Community', true), web('https://visualstudio.microsoft.com/'));
d('github-desktop', 'GitHub Desktop', 'GitHub', 'Giao diện đồ họa cho Git/GitHub.', ['development'], ['it'], L('open_source', 'MIT'), W('GitHub.GitHubDesktop', false), web('https://desktop.github.com/'));
d('nodejs-lts', 'Node.js LTS', 'OpenJS Foundation', 'Môi trường chạy JavaScript.', ['development'], ['it'], L('open_source', 'MIT'), W('OpenJS.NodeJS.LTS', true), web('https://nodejs.org/'), { platforms: all });
d('python', 'Python 3.13', 'Python Software Foundation', 'Ngôn ngữ lập trình Python.', ['development'], ['it'], L('open_source', 'PSF License'), W('Python.Python.3.13', false), web('https://www.python.org/'), { platforms: all });
d('docker-desktop', 'Docker Desktop', 'Docker', 'Chạy container trên máy tính.', ['development'], ['it'], L('freemium', 'Proprietary', 'Miễn phí cho cá nhân/doanh nghiệp nhỏ; doanh nghiệp lớn cần thuê bao.', 'subscription'), W('Docker.DockerDesktop', true), web('https://www.docker.com/products/docker-desktop/'));
d('postman', 'Postman', 'Postman', 'Kiểm thử API.', ['development'], ['it'], L('freemium', 'Proprietary', undefined, 'freemium'), W('Postman.Postman', false), web('https://www.postman.com/downloads/'), { requiresAccount: true });
d('dbeaver', 'DBeaver Community', 'DBeaver Corp', 'Công cụ quản lý cơ sở dữ liệu.', ['development'], ['it'], L('open_source', 'Apache 2.0', 'Bản PRO trả phí.'), W('DBeaver.DBeaver.Community', true), web('https://dbeaver.io/'), { platforms: all });
d('windows-terminal', 'Windows Terminal', 'Microsoft', 'Terminal hiện đại cho Windows.', ['development', 'system'], ['it'], L('open_source', 'MIT'), W('Microsoft.WindowsTerminal', false), web('https://github.com/microsoft/terminal'), { resourceType: 'system_utility' });
d('powershell', 'PowerShell 7', 'Microsoft', 'Shell và ngôn ngữ kịch bản đa nền tảng.', ['development', 'system'], ['it'], L('open_source', 'MIT'), W('Microsoft.PowerShell', true), web('https://github.com/PowerShell/PowerShell'), { resourceType: 'system_utility', platforms: all });
d('putty', 'PuTTY', 'Simon Tatham', 'Client SSH/Telnet.', ['network'], ['it'], L('open_source', 'MIT'), W('PuTTY.PuTTY', true), web('https://www.chiark.greenend.org.uk/~sgtatham/putty/'), { portable: true });
d('winscp', 'WinSCP', 'Martin Přikryl', 'Truyền tệp SFTP/FTP/SCP.', ['network', 'file_management'], ['it'], L('open_source', 'GNU GPL v3'), W('WinSCP.WinSCP', false), web('https://winscp.net/'), { portable: true });
d('filezilla', 'FileZilla Client', 'Tim Kosse', 'Client FTP/SFTP.', ['network', 'file_management'], ['it'], L('open_source', 'GNU GPL v2', 'Bản Pro trả phí.'), M('official_installer'), web('https://filezilla-project.org/'), { platforms: all, vs: 'official website (không có package WinGet chính thức được xác minh)' });
d('unity-hub', 'Unity Hub', 'Unity Technologies', 'Quản lý phiên bản Unity Editor.', ['development', 'game'], ['it', 'graphics'], L('freemium', 'Proprietary', 'Unity Personal miễn phí theo điều kiện doanh thu.', 'subscription'), W('Unity.UnityHub', true), web('https://unity.com/download'), { requiresAccount: true });
d('godot', 'Godot Engine', 'Godot Foundation', 'Game engine mã nguồn mở.', ['development', 'game'], ['it', 'graphics'], L('open_source', 'MIT'), W('GodotEngine.GodotEngine', false), web('https://godotengine.org/'), { platforms: all, portable: true });
d('hwinfo', 'HWiNFO', 'REALiX', 'Thông tin và giám sát phần cứng.', ['system'], ['it'], L('freemium', 'Proprietary', 'Miễn phí cá nhân; bản Pro trả phí.'), W('REALiX.HWiNFO', true), web('https://www.hwinfo.com/'), { resourceType: 'system_utility', portable: true });
d('cpu-z', 'CPU-Z', 'CPUID', 'Thông tin CPU, mainboard, RAM.', ['system'], ['it'], L('free', 'Freeware'), W('CPUID.CPU-Z', true), web('https://www.cpuid.com/softwares/cpu-z.html'), { resourceType: 'system_utility', portable: true });
d('gpu-z', 'GPU-Z', 'TechPowerUp', 'Thông tin card đồ họa.', ['system'], ['it'], L('free', 'Freeware'), W('TechPowerUp.GPU-Z', true), web('https://www.techpowerup.com/gpuz/'), { resourceType: 'system_utility', portable: true });
d('crystaldiskinfo', 'CrystalDiskInfo', 'Crystal Dew World', 'Kiểm tra sức khỏe ổ cứng.', ['system'], ['it'], L('open_source', 'MIT'), W('CrystalDewWorld.CrystalDiskInfo', true), web('https://crystalmark.info/en/software/crystaldiskinfo/'), { resourceType: 'system_utility', portable: true });
d('rufus', 'Rufus', 'Pete Batard', 'Tạo USB khởi động.', ['system'], ['it'], L('open_source', 'GNU GPL v3'), W('Rufus.Rufus', false), web('https://rufus.ie/'), { resourceType: 'system_utility', portable: true });
d('ventoy', 'Ventoy', 'Ventoy', 'USB khởi động nhiều ISO.', ['system'], ['it'], L('open_source', 'GNU GPL v3'), W('Ventoy.Ventoy', false), web('https://www.ventoy.net/'), { resourceType: 'system_utility', portable: true });
d('tailscale', 'Tailscale', 'Tailscale Inc.', 'Mạng riêng ảo dựa trên WireGuard.', ['network', 'security'], ['it'], L('freemium', 'BSD-3 (client) / Proprietary (dịch vụ)', 'Gói cá nhân miễn phí.', 'freemium'), W('Tailscale.Tailscale', true), web('https://tailscale.com/'), { platforms: all, requiresAccount: true });
d('wireguard', 'WireGuard', 'WireGuard LLC', 'VPN hiện đại, nhanh.', ['network', 'security'], ['it'], L('open_source', 'MIT / GPL v2'), W('WireGuard.WireGuard', true), web('https://www.wireguard.com/'), { platforms: all });
d('google-chrome', 'Google Chrome', 'Google', 'Trình duyệt web.', ['browser'], ['office', 'design', 'graphics', 'it'], L('free', 'Proprietary'), W('Google.Chrome', true), web('https://www.google.com/chrome/'), { platforms: all });
d('firefox', 'Mozilla Firefox', 'Mozilla', 'Trình duyệt web mã nguồn mở.', ['browser'], ['office', 'it'], L('open_source', 'MPL 2.0'), W('Mozilla.Firefox', true), web('https://www.mozilla.org/firefox/'), { platforms: all });

// ---- Web services ----
const ws = (id, name, pub, desc, cat, occ, lic, url) => d(id, name, pub, desc, cat, occ, lic, M('bookmark'), web(url), { resourceType: 'web_service', platforms: ['web'], vs: 'official website' });
ws('photopea', 'Photopea', 'Photopea', 'Trình chỉnh ảnh chạy trên trình duyệt.', ['graphics'], ['design', 'graphics'], L('freemium', 'Proprietary', 'Miễn phí có quảng cáo; Premium trả phí.'), 'https://www.photopea.com/');
ws('behance', 'Behance', 'Adobe', 'Mạng xã hội portfolio sáng tạo.', ['inspiration'], ['design', 'graphics'], L('free', 'Proprietary'), 'https://www.behance.net/');
ws('dribbble', 'Dribbble', 'Dribbble', 'Cảm hứng thiết kế UI/UX.', ['inspiration'], ['design'], L('freemium', 'Proprietary'), 'https://dribbble.com/');
ws('pinterest', 'Pinterest', 'Pinterest', 'Moodboard và cảm hứng hình ảnh.', ['inspiration'], ['design', 'graphics'], L('free', 'Proprietary'), 'https://www.pinterest.com/');
ws('unsplash', 'Unsplash', 'Unsplash', 'Ảnh stock miễn phí.', ['assets'], ['design', 'graphics'], L('freemium', 'Unsplash License', 'Unsplash+ trả phí.'), 'https://unsplash.com/');
ws('pexels', 'Pexels', 'Pexels', 'Ảnh và video stock miễn phí.', ['assets'], ['design', 'graphics'], L('free', 'Pexels License'), 'https://www.pexels.com/');
ws('google-fonts', 'Google Fonts', 'Google', 'Thư viện phông chữ mở.', ['assets'], ['design'], L('open_source', 'OFL / Apache 2.0 (tùy phông)'), 'https://fonts.google.com/');
ws('coolors', 'Coolors', 'Coolors', 'Tạo bảng màu.', ['design'], ['design'], L('freemium', 'Proprietary'), 'https://coolors.co/');

// ---- Chrome extensions ----
const ce = (id, name, pub, desc, cat, occ, lic, storeId, url) => d(id, name, pub, desc, cat, occ, lic, M('chrome_web_store'), { officialWebsite: url, chromeWebStore: `https://chromewebstore.google.com/detail/${storeId}` }, { resourceType: 'chrome_extension', platforms: ['chrome'], vs: 'Chrome Web Store' });
ce('ext-bitwarden', 'Bitwarden (extension)', 'Bitwarden', 'Trình quản lý mật khẩu.', ['security'], ['office', 'it'], L('freemium', 'GPL v3 / Proprietary'), 'nngceckbapebfimnlniiiahkandclblb', 'https://bitwarden.com/');
ce('ext-google-translate', 'Google Translate', 'Google', 'Dịch nhanh trên trang web.', ['language'], ['office'], L('free', 'Proprietary'), 'aapbdbdomjkkjkaonfhkkikfgjllcleb', 'https://translate.google.com/');
ce('ext-deepl', 'DeepL', 'DeepL SE', 'Dịch và viết bằng AI.', ['language'], ['office'], L('freemium', 'Proprietary'), 'cofdbpoegempjloogbagkncekinflcnj', 'https://www.deepl.com/');
ce('ext-dark-reader', 'Dark Reader', 'Dark Reader Ltd', 'Chế độ tối cho mọi trang web.', ['productivity'], ['office', 'it', 'design'], L('open_source', 'MIT'), 'eimadpbcbfnmbkopoojfekhnkhdbieeh', 'https://darkreader.org/');
ce('ext-languagetool', 'LanguageTool', 'LanguageTooler GmbH', 'Kiểm tra ngữ pháp.', ['language'], ['office'], L('freemium', 'Proprietary'), 'oldceeleldhonbafppcapldpdifcinji', 'https://languagetool.org/');
ce('ext-gofullpage', 'GoFullPage', 'Full Page LLC', 'Chụp toàn trang web.', ['productivity'], ['design', 'office'], L('freemium', 'Proprietary'), 'fdpohaocaechififmbbbbbknoalclacl', 'https://gofullpage.com/');
ce('ext-onetab', 'OneTab', 'OneTab', 'Gom tab để tiết kiệm bộ nhớ.', ['productivity'], ['office'], L('free', 'Proprietary'), 'chphlpgkkbolifaimnlloiipkdnihall', 'https://www.one-tab.com/');
ce('ext-react-devtools', 'React Developer Tools', 'Meta', 'Gỡ lỗi ứng dụng React.', ['development'], ['it'], L('open_source', 'MIT'), 'fmkadmapgofadopljbjfkapdkoienihi', 'https://react.dev/learn/react-developer-tools');
ce('ext-vue-devtools', 'Vue.js devtools', 'Vue.js', 'Gỡ lỗi ứng dụng Vue.', ['development'], ['it'], L('open_source', 'MIT'), 'nhdogjmejiglipccpnnnanhbledajbpd', 'https://devtools.vuejs.org/');
ce('ext-wappalyzer', 'Wappalyzer', 'Wappalyzer', 'Nhận diện công nghệ của website.', ['development'], ['it', 'design'], L('freemium', 'Proprietary'), 'gppongmhjkpfnbhagpmjfkannfbllamg', 'https://www.wappalyzer.com/');
ce('ext-whatfont', 'WhatFont', 'Chengyin Liu', 'Nhận diện phông chữ trên trang.', ['design'], ['design'], L('free', 'Proprietary'), 'jabopobgcpjmedljpbcaablpmlmfcogm', 'https://chengyinliu.com/whatfont.html');
ce('ext-colorzilla', 'ColorZilla', 'ColorZilla', 'Lấy mã màu trên trang.', ['design'], ['design'], L('free', 'Proprietary'), 'bhlhnicpbhignbdhedgjhgdocnmhomnp', 'https://www.colorzilla.com/');

const ids = new Set();
for (const a of apps) { if (ids.has(a.appId)) throw new Error('dup ' + a.appId); ids.add(a.appId); }
const catalog = { catalogVersion: '2026.12.03', schemaVersion: '1.0', generatedAt: '2026-12-03T00:00:00Z', apps };
fs.writeFileSync(process.argv[2], JSON.stringify(catalog, null, 2) + '\n');
console.log(apps.length, 'apps;', apps.filter(a => a.install.supportedByAgent).length, 'agent-supported');
