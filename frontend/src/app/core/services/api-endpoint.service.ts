import { Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface ApiConnectionConfig {
  apiUrl: string;
  mode: 'local' | 'tunnel' | 'production';
}

@Injectable({ providedIn: 'root' })
export class ApiEndpointService {
  private readonly storageKey = 'finances_api_connection';

  getConfig(): ApiConnectionConfig {
    const stored = localStorage.getItem(this.storageKey);
    if (!stored) {
      return { apiUrl: this.normalize(environment.apiUrl), mode: 'local' };
    }

    try {
      const parsed = JSON.parse(stored) as Partial<ApiConnectionConfig>;
      return {
        apiUrl: this.normalize(parsed.apiUrl || environment.apiUrl),
        mode: parsed.mode || 'local'
      };
    } catch {
      return { apiUrl: this.normalize(environment.apiUrl), mode: 'local' };
    }
  }

  get apiUrl(): string {
    return this.getConfig().apiUrl;
  }

  buildUrl(path: string): string {
    const cleanPath = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiUrl}${cleanPath}`;
  }

  saveConfig(config: ApiConnectionConfig): void {
    localStorage.setItem(this.storageKey, JSON.stringify({
      ...config,
      apiUrl: this.normalize(config.apiUrl)
    }));
  }

  reset(): void {
    localStorage.removeItem(this.storageKey);
  }

  normalize(url: string): string {
    const trimmed = (url || '').trim().replace(/\/+$/, '');
    if (!trimmed) {
      return environment.apiUrl.replace(/\/+$/, '');
    }

    return trimmed.endsWith('/api') ? trimmed : `${trimmed}/api`;
  }
}
