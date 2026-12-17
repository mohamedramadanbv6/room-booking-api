import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // The app has no router: it is one page with three sections. If you add
    // routes later, add a rewrite to /index.html on the static site as well.
    provideHttpClient(),
  ],
};
