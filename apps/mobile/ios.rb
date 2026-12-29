# Run after tauri ios init, before generating the final Xcode project.
require 'yaml'
require 'fileutils'
root = File.expand_path('../windows/src-tauri/gen/apple', __dir__)
spec = File.join(root, 'project.yml')
project = YAML.load_file(spec)
targets = project.fetch('targets')
main = targets.values.find { |t| t['type'] == 'application' && t['platform'] == 'iOS' }
abort 'Missing iOS application target' unless main
dir = File.join(root, 'Widget')
FileUtils.mkdir_p(dir)
FileUtils.cp(File.join(__dir__, 'PetWidget.swift'), dir)
FileUtils.cp(File.expand_path('../../assets/pets.png', __dir__), dir)
targets['PetWidget'] = {
  'type' => 'app-extension', 'platform' => 'iOS', 'deploymentTarget' => '17.0',
  'sources' => ['Widget'],
  'settings' => {'base' => {'PRODUCT_BUNDLE_IDENTIFIER' => 'com.mogumo.catcursor.widget',
    'SWIFT_VERSION' => '5.0', 'SKIP_INSTALL' => 'YES'}},
  'info' => {'path' => 'Widget/Info.plist', 'properties' => {
    'CFBundleDisplayName' => 'Cat Cursor', 'CFBundleShortVersionString' => '0.1.0',
    'CFBundleVersion' => '1', 'NSExtension' => {'NSExtensionPointIdentifier' => 'com.apple.widgetkit-extension'}
  }}
}
main['dependencies'] ||= []
dep = {'target'=>'PetWidget','embed'=>true}
main['dependencies'] << dep unless main['dependencies'].include?(dep)
File.write(spec, YAML.dump(project))
Dir.chdir(root) { system('xcodegen','generate') || abort('XcodeGen failed') }
