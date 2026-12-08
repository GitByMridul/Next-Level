import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

/** Mirrors the backend's HealthResponse record (C# PascalCase -> JSON camelCase). */
export interface HealthResponse {
  status: string;
  serverTimeUtc: string;
}

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  /** Relative URL: in dev, proxy.conf.json forwards /api to the .NET API. */
  check(): Observable<HealthResponse> {
    return this.http.get<HealthResponse>('/api/health');
  }
}
