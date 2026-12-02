import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from './api.config';
import { Airport, FlightSearchResponse, SearchCriteria } from './models';

@Injectable({ providedIn: 'root' })
export class SkyrouteApi {
  private readonly http = inject(HttpClient);

  getAirports(): Observable<Airport[]> {
    return this.http.get<Airport[]>(`${API_BASE_URL}/api/airports`);
  }

  searchFlights(criteria: SearchCriteria): Observable<FlightSearchResponse> {
    const params = new HttpParams()
      .set('origin', criteria.origin)
      .set('destination', criteria.destination)
      .set('departureDate', criteria.departureDate)
      .set('passengers', criteria.passengers)
      .set('cabin', criteria.cabin);

    return this.http.get<FlightSearchResponse>(`${API_BASE_URL}/api/flights/search`, { params });
  }
}
