import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HealthService } from './health.service';

describe('HealthService', () => {
  let service: HealthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(HealthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('reports ready for a healthy response', () => {
    let ready: boolean | undefined;

    service.isReady().subscribe((value) => {
      ready = value;
    });

    const request = httpMock.expectOne('/api/v1/health/ready');
    expect(request.request.method).toBe('GET');
    request.flush('Healthy', { status: 200, statusText: 'OK' });

    expect(ready).toBe(true);
  });

  it('reports not ready when the API fails', () => {
    let ready: boolean | undefined;

    service.isReady().subscribe((value) => {
      ready = value;
    });

    httpMock
      .expectOne('/api/v1/health/ready')
      .flush('Unhealthy', { status: 503, statusText: 'Service Unavailable' });

    expect(ready).toBe(false);
  });
});
