import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of } from 'rxjs';
import { ClientResponseDto } from '../models/dtos/client-response-dto';
import { ClientNotesUpdateDto } from '../models/dtos/client-notes-update-dto';
import { ApiResponse } from '../models/api-response';
import { environment } from '../environments/environment';
import { ClientAddDto } from '../models/dtos/client-add-dto';
import { AccountService } from './account.service';
import { ClientUpdateDto } from '../models/dtos/client-update-dto';

@Injectable({
  providedIn: 'root'
})

export class ClientService {
  http = inject(HttpClient);
  baseUrl = environment.apiUrl;
  accountService = inject(AccountService);

  getAllTrainerClients() : Observable<ApiResponse<ClientResponseDto[]>>{
    return this.http.get<ApiResponse<ClientResponseDto[]>>( this.baseUrl + `client/allTrainerClients`)
  }

  getClientNameById(clientId: number) : Observable<ApiResponse<string>>{
    return this.http.get<ApiResponse<string>>(this.baseUrl + `client/getClientById?clientId=${clientId}`)
  }

  updateClient(newClient : ClientUpdateDto) : Observable<ApiResponse<any>>{
    return this.http.put<any>( this.baseUrl + "client/newClientInformation", newClient);
  }

  updateClientNotes(notesInfo: ClientNotesUpdateDto) : Observable<ApiResponse<string>>{
    return this.http.put<ApiResponse<string>>(this.baseUrl + 'client/updateClientNotes', notesInfo);
  }

  deleteClient(clientId: number) : Observable<ApiResponse<any>>{
    return this.http.delete<any>( this.baseUrl + `client/removeClientById?clientId=${clientId}`);
  }

  addClient(newClient: ClientAddDto): Observable<ApiResponse<ClientAddDto>>{
    return this.http.post<ApiResponse<ClientAddDto>>(this.baseUrl + `client/addNewClient`, newClient);
  }

  gatherClientNames(): Observable<{id: number, name: string}[]>{
    return this.getAllTrainerClients().pipe(
        map(response => response.data?.map(x => ({id: x.id , name: x.firstName})) ?? []),
        catchError(() => of([]))
    );
  }
}
