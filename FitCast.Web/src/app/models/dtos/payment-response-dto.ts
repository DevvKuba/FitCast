export interface PaymentResponseDto {
  id: number;
  clientId: number | null;
  clientName: string;
  amount: number;
  currency: string;
  numberOfSessions: number;
  paymentDate: string;
  confirmed: boolean;
}
