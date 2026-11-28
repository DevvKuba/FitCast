import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { WorkoutResponseDto } from '../models/dtos/workout-response-dto';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/api-response';
import { environment } from '../environments/environment';
import { WorkoutAddDto } from '../models/dtos/workout-add-dto';
import { WorkoutUpdateDto } from '../models/dtos/workout-update-dto';

@Injectable({
  providedIn: 'root'
})
export class WorkoutService {
  http = inject(HttpClient);
  baseUrl = environment.apiUrl;

  retrieveTrainerClientWorkouts(): Observable<ApiResponse<WorkoutResponseDto[]>> {
    return this.http.get<ApiResponse<WorkoutResponseDto[]>>(this.baseUrl + `workout/GetTrainerWorkouts`);
  }

  retrieveClientSpecificWorkouts(clientId: number): Observable<ApiResponse<WorkoutResponseDto[]>>{
    return this.http.get<ApiResponse<WorkoutResponseDto[]>>(this.baseUrl + `workout/GetClientSpecificWorkouts?clientId=${clientId}`);
  }

  addWorkout(newWorkout : WorkoutAddDto) : Observable<ApiResponse<string>>{
    return this.http.post<ApiResponse<string>>(this.baseUrl + 'workout/Manual/NewWorkout', newWorkout);
  }

  quickAddWorkout(clientId: number) : Observable<ApiResponse<string>>{
    return this.http.post<ApiResponse<string>>(this.baseUrl + `workout/quickAddWorkout?clientId=${clientId}`, null);
  }

  updateWorkout(updatedWorkoutInfo: WorkoutUpdateDto) : Observable<ApiResponse<any>>{
    return this.http.put<any>(this.baseUrl + 'workout/updateWorkout', updatedWorkoutInfo);
  }

  deleteWorkout(workoutId : number) : Observable<ApiResponse<any>>{
    return this.http.delete<any>(this.baseUrl + `workout/DeleteWorkout?workoutId=${workoutId}`);
  }
}
