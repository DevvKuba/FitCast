export interface WorkoutResponseDto {
  id: number;
  clientName: string;
  workoutTitle: string;
  sessionDate: string;
  currentBlockSession?: number;
  totalBlockSessions?: number;
  duration: number;
  startDateTime?: string;
  endDateTime?: string;
}
