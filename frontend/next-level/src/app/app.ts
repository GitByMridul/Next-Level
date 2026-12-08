import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterOutlet } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { HealthService } from './core/health.service';

type ApiStatus = 'checking' | 'online' | 'offline';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly health = inject(HealthService);

  protected readonly apiStatus = toSignal(
    this.health.check().pipe(
      map((): ApiStatus => 'online'),
      catchError(() => of<ApiStatus>('offline')),
    ),
    { initialValue: 'checking' as ApiStatus },
  );
}
