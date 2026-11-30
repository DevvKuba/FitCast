export interface ClientResponseDto {
  id: number;
  firstName: string;
  surname?: string;
  isActive: boolean;
  currentBlockSession: number;
  totalBlockSessions: number;
  createdAt: string;
  notes?: string | null;
}
