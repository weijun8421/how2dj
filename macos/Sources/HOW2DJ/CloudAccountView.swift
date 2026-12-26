import SwiftUI
import HOW2DJCore

struct CloudAccountView: View {
    @EnvironmentObject private var model: AppModel
    @Environment(\.dismiss) private var dismiss
    @State private var isRegister = false
    @State private var email = ""
    @State private var password = ""
    @State private var confirmPassword = ""
    @State private var formError = ""

    private var theme: AppTheme { AppTheme(dark: model.darkTheme) }

    var body: some View {
        VStack(spacing: 0) {
            HStack {
                VStack(alignment: .leading, spacing: 3) {
                    Text(model.text("云端账号", "Cloud Account"))
                        .font(.system(size: 22, weight: .bold))
                        .foregroundStyle(theme.text)
                    Text(model.text("可选功能；不登录也能使用全部本地接歌与 Set 功能。", "Optional. All local recommendations and Sets work without an account."))
                        .font(.system(size: 11))
                        .foregroundStyle(theme.secondary)
                }
                Spacer()
                Button(model.text("关闭", "Close")) { dismiss() }
            }
            .padding(.horizontal, 24)
            .padding(.vertical, 18)
            Rectangle().fill(theme.separator).frame(height: 1)

            ScrollView {
                VStack(spacing: 16) {
                    if model.isCloudLoggedIn { signedInView } else { signInView }
                    if !model.cloudNotice.isEmpty || !formError.isEmpty {
                        HStack(alignment: .top, spacing: 8) {
                            Image(systemName: "info.circle")
                            Text(formError.isEmpty ? model.cloudNotice : formError)
                                .fixedSize(horizontal: false, vertical: true)
                            Spacer()
                        }
                        .font(.system(size: 12))
                        .foregroundStyle(formError.isEmpty ? theme.blue : theme.warning)
                        .padding(12)
                        .background(theme.card, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
                    }
                }
                .padding(24)
            }
        }
        .frame(width: 590, height: 650)
        .background(theme.background)
        .preferredColorScheme(model.darkTheme ? .dark : .light)
    }

    private var signInView: some View {
        VStack(alignment: .leading, spacing: 14) {
            Picker("", selection: $isRegister) {
                Text(model.text("登录", "Sign In")).tag(false)
                Text(model.text("注册", "Create Account")).tag(true)
            }
            .pickerStyle(.segmented)
            .labelsHidden()

            VStack(alignment: .leading, spacing: 6) {
                Text(model.text("邮箱", "Email")).font(.system(size: 11, weight: .medium)).foregroundStyle(theme.secondary)
                TextField("name@example.com", text: $email)
                    .textFieldStyle(.roundedBorder)
                    .textContentType(.emailAddress)
            }
            VStack(alignment: .leading, spacing: 6) {
                Text(model.text("密码", "Password")).font(.system(size: 11, weight: .medium)).foregroundStyle(theme.secondary)
                SecureField(model.text("至少 6 位", "At least 6 characters"), text: $password)
                    .textFieldStyle(.roundedBorder)
            }
            if isRegister {
                VStack(alignment: .leading, spacing: 6) {
                    Text(model.text("确认密码", "Confirm Password")).font(.system(size: 11, weight: .medium)).foregroundStyle(theme.secondary)
                    SecureField(model.text("再次输入密码", "Enter password again"), text: $confirmPassword)
                        .textFieldStyle(.roundedBorder)
                }
            }
            Button {
                submit()
            } label: {
                HStack {
                    if model.cloudBusy { ProgressView().controlSize(.small) }
                    Text(isRegister ? model.text("注册账号", "Create Account") : model.text("登录", "Sign In"))
                        .font(.system(size: 13, weight: .semibold))
                }
                .frame(maxWidth: .infinity)
                .frame(height: 34)
            }
            .buttonStyle(.borderedProminent)
            .tint(theme.accent)
            .disabled(model.cloudBusy || email.trimmingCharacters(in: .whitespaces).isEmpty || password.isEmpty)

            if isRegister {
                Text(model.text("注册后可能需要到邮箱点击验证链接，再回来登录。", "You may need to confirm your email before signing in."))
                    .font(.system(size: 11))
                    .foregroundStyle(theme.faint)
            }
        }
        .padding(18)
        .background(theme.card, in: RoundedRectangle(cornerRadius: 14, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 14, style: .continuous).stroke(theme.separator, lineWidth: 1))
    }

    private var signedInView: some View {
        VStack(alignment: .leading, spacing: 16) {
            HStack(spacing: 12) {
                ZStack {
                    Circle().fill(theme.accentSoft).frame(width: 46, height: 46)
                    Image(systemName: "person.crop.circle.fill").font(.system(size: 24)).foregroundStyle(theme.accent)
                }
                VStack(alignment: .leading, spacing: 3) {
                    Text(model.cloudDisplayName.isEmpty ? model.cloudEmail : model.cloudDisplayName)
                        .font(.system(size: 17, weight: .bold)).foregroundStyle(theme.text)
                    Text(model.cloudEmail).font(.system(size: 12)).foregroundStyle(theme.secondary)
                }
                Spacer()
                if model.cloudBusy { ProgressView().controlSize(.small) }
            }

            Rectangle().fill(theme.separator).frame(height: 1)

            HStack(spacing: 10) {
                cloudAction(model.text("上传配置", "Upload Settings"), detail: model.text("主题、语言、曲风修改", "Theme, language, styles"), icon: "arrow.up.circle") {
                    await model.cloudUploadConfig()
                }
                cloudAction(model.text("下载配置", "Download Settings"), detail: model.text("从云端恢复本地设置", "Restore settings from cloud"), icon: "arrow.down.circle") {
                    await model.cloudDownloadConfig()
                }
            }
            HStack(spacing: 10) {
                cloudAction(model.text("上传接歌历史", "Upload Mix History"), detail: model.text("把 Serato 历史用于跨用户接歌推荐", "Contribute Serato transitions to cloud recommendations"), icon: "arrow.up.circle") {
                    await model.cloudUploadHistory()
                }
                cloudAction(model.text("下载接歌历史", "Download Mix History"), detail: model.downloadedCloudHistoryCount > 0
                            ? model.text("本地已保存 \(model.downloadedCloudHistoryCount) 条，可再次下载更新", "\(model.downloadedCloudHistoryCount) saved locally; download again to refresh")
                            : model.text("恢复云端保存的全部接歌记录并合并到推荐", "Restore your saved transitions and merge them into recommendations"), icon: "arrow.down.circle") {
                    await model.cloudDownloadHistory()
                }
            }
            if model.downloadedCloudHistoryCount > 0 {
                HStack(spacing: 6) {
                    Image(systemName: "internaldrive.fill")
                    Text(model.text("本地已保存云端接歌历史：\(model.downloadedCloudHistoryCount) 条，匹配当前曲库 \(model.downloadedCloudHistoryMatchedCount) 条", "Saved cloud history: \(model.downloadedCloudHistoryCount) transitions, \(model.downloadedCloudHistoryMatchedCount) match this library"))
                    Spacer()
                }
                .font(.system(size: 10))
                .foregroundStyle(theme.secondary)
            }

            HStack {
                if model.cloudLastSync > 0 {
                    Text(model.text("上次同步：", "Last sync: ") + dateText(model.cloudLastSync))
                        .font(.system(size: 11)).foregroundStyle(theme.faint)
                }
                Spacer()
                Button(model.text("退出登录", "Sign Out")) { Task { await model.cloudSignOut() } }
                    .disabled(model.cloudBusy)
            }
        }
        .padding(18)
        .background(theme.card, in: RoundedRectangle(cornerRadius: 14, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 14, style: .continuous).stroke(theme.separator, lineWidth: 1))
    }

    private func cloudAction(_ title: String, detail: String, icon: String, action: @escaping () async -> Void) -> some View {
        Button {
            Task { await action() }
        } label: {
            HStack(spacing: 10) {
                Image(systemName: icon).font(.system(size: 22, weight: .light)).foregroundStyle(theme.blue)
                VStack(alignment: .leading, spacing: 2) {
                    Text(title).font(.system(size: 13, weight: .semibold)).foregroundStyle(theme.text)
                    Text(detail).font(.system(size: 10)).foregroundStyle(theme.secondary).lineLimit(2)
                }
                Spacer()
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 8)
            .frame(maxWidth: .infinity, minHeight: 76, maxHeight: 76, alignment: .leading)
            .background(theme.surface, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).stroke(theme.separator.opacity(0.7), lineWidth: 1))
        }
        .buttonStyle(.plain)
        .disabled(model.cloudBusy)
    }

    private func submit() {
        formError = ""
        let cleanEmail = email.trimmingCharacters(in: .whitespacesAndNewlines)
        guard cleanEmail.contains("@"), cleanEmail.contains(".") else { formError = model.text("请输入有效邮箱", "Enter a valid email"); return }
        guard password.count >= 6 else { formError = model.text("密码至少需要 6 位", "Password must be at least 6 characters"); return }
        if isRegister, password != confirmPassword { formError = model.text("两次输入的密码不一致", "Passwords do not match"); return }
        Task {
            if isRegister { await model.cloudSignUp(email: cleanEmail, password: password) }
            else { await model.cloudSignIn(email: cleanEmail, password: password) }
            if model.isCloudLoggedIn { password = ""; confirmPassword = "" }
        }
    }

    private func dateText(_ unix: Int64) -> String {
        let formatter = DateFormatter()
        formatter.dateFormat = "yyyy-MM-dd HH:mm"
        return formatter.string(from: Date(timeIntervalSince1970: Double(unix)))
    }
}
