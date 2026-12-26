import SwiftUI
import HOW2DJCore

struct AboutView: View {
    @EnvironmentObject private var model: AppModel
    @Environment(\.dismiss) private var dismiss

    private var theme: AppTheme { AppTheme(dark: model.darkTheme) }

    var body: some View {
        VStack(spacing: 0) {
            Group {
                if let penguin = BrandAssets.penguin {
                    Image(nsImage: penguin)
                        .resizable()
                        .interpolation(.high)
                        .scaledToFill()
                } else {
                    ZStack {
                        theme.accentSoft
                        Image(systemName: "person.crop.circle.fill")
                            .font(.system(size: 52))
                            .foregroundStyle(theme.secondary)
                    }
                }
            }
            .frame(width: 110, height: 110)
            .clipShape(Circle())
            .overlay(Circle().stroke(theme.separator, lineWidth: 1))
            .padding(.top, 26)

            Text("HOW 2 DJ")
                .font(.system(size: 25, weight: .bold))
                .foregroundStyle(theme.text)
                .padding(.top, 15)

            Text(model.text("HOW 2 DJ接歌助手", "HOW 2 DJ Companion"))
                .font(.system(size: 13))
                .foregroundStyle(theme.secondary)
                .padding(.top, 5)

            Text(model.text("版本 2.0", "Version 2.0"))
                .font(.system(size: 14, weight: .bold))
                .foregroundStyle(theme.accent)
                .padding(.top, 8)

            Text("Producer: 阿伟")
                .font(.system(size: 16))
                .foregroundStyle(theme.text)
                .padding(.top, 13)

            Text(model.text("WeChat：weijun8421", "WeChat: weijun8421"))
                .font(.system(size: 16))
                .foregroundStyle(theme.text)
                .padding(.top, 8)

            Text(model.text("Email：2696469471@qq.com", "Email: 2696469471@qq.com"))
                .font(.system(size: 16))
                .foregroundStyle(theme.text)
                .padding(.top, 8)

            Spacer(minLength: 12)

            Button(model.text("关闭", "Close")) { dismiss() }
                .font(.system(size: 13))
                .buttonStyle(AboutCloseButtonStyle(theme: theme))
                .keyboardShortcut(.defaultAction)

            Spacer(minLength: 18)
        }
        .frame(width: 360, height: 410)
        .background(theme.background)
        .preferredColorScheme(model.darkTheme ? .dark : .light)
        .onExitCommand { dismiss() }
    }
}

private struct AboutCloseButtonStyle: ButtonStyle {
    let theme: AppTheme

    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .foregroundStyle(theme.text)
            .frame(width: 90, height: 32)
            .background(configuration.isPressed ? theme.cardHover : theme.card)
            .overlay(Rectangle().stroke(theme.secondary.opacity(0.8), lineWidth: 1))
            .opacity(configuration.isPressed ? 0.78 : 1)
    }
}
