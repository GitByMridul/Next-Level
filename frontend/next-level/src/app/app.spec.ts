import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { App } from './app';

describe('App', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('shows "online" when the API health check succeeds', async () => {
    const fixture = TestBed.createComponent(App);
    httpMock.expectOne('/api/health').flush({ status: 'ok', serverTimeUtc: '2026-01-01T00:00:00Z' });
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).querySelector('.status')?.textContent;
    expect(text).toContain('online');
  });

  it('shows "offline" when the API is unreachable', async () => {
    const fixture = TestBed.createComponent(App);
    httpMock.expectOne('/api/health').error(new ProgressEvent('error'));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).querySelector('.status')?.textContent;
    expect(text).toContain('offline');
  });
});
