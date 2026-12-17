import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);
  private readonly readinessUrl = `${environment.apiBaseUrl}/health/ready`;

  isReady(): Observable<boolean> {
    return this.http
      .get(this.readinessUrl, { observe: 'response', responseType: 'text' })
      .pipe(
        map((response) => response.status === 200 && response.body?.trim() === 'Healthy'),
        catchError(() => of(false)),
      );
  }
}
