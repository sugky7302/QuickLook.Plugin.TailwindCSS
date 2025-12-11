![QuickLook icon](https://user-images.githubusercontent.com/1687847/29485863-8cd61b7c-84e2-11e7-97d5-eacc2ba10d28.png)

# QuickLook.Plugin.TailwindCSS

Design a WebView2 engine and download TailwindCSS to ensure HTML can be rendered correctly.

## Requirement
- Microsoft WebView2 Runtime
- .NET Framework SDK 4.6+
- .NET SDK 9.0+
- npm

## Development

1. Clone this project. Do not forget to update submodules.
2. Run `npx tailwindcss -i ./input.css -o ./tailwind.css --minify`.
   > If you want to render more TailwindCSS classes, you can edit the safelist in `tailwind.config.js`.
3. Build project with `Release` profile.
4. Run `Scripts\pack-zip.ps1`.
5. You should find a file named `QuickLook.Plugin.TailwindCSS.qlplugin` in the project directory.

## License

MIT License.
