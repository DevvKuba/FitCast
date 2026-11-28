export interface TrainerProfileDto {
  firstName: string;
  surname?: string;
  email?: string;
  phoneNumber?: string;
  businessName?: string;
  averageSessionPrice?: number;
  defaultCurrency?: string;
  timeZoneId: string;
  calendarSyncEnabled: boolean;
}
