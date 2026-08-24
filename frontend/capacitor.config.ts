import type { CapacitorConfig } from '@capacitor/cli';

const config: CapacitorConfig = {
  appId: 'com.financesplatform.app',
  appName: 'Finances Platform',
  webDir: 'dist/finances-web/browser',
  bundledWebRuntime: false,
  server: {
    androidScheme: 'https'
  }
};

export default config;
