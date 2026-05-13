namespace RentalManagement.Domain.Enums;

public enum UserRole { Admin = 0, User = 1 }
public enum ContractStatus { Active = 0, Closed = 1, Cancelled = 2 }
public enum RentalType { Daily = 0, Weekly = 1, Monthly = 2, Yearly = 3 }
public enum RecurringDate { ContractDate = 0, FirstOfMonth = 1, LastOfMonth = 2 }
public enum CustomerType { Individual = 0, Legal = 1 }
public enum IndividualStatus { Active = 0, Blocked = 1, Passive = 2 }
public enum IndividualGroup { Vip = 0, Regular = 1, New = 2 }
public enum LegalClassification { Private = 0, Public = 1, Nonprofit = 2 }
public enum Currency { AZN = 0, USD = 1, RUB = 2 }
public enum EventType { Qaza = 0, Temir = 1, Servis = 2, Sigorta = 3, Yoxlama = 4, Diger = 5 }
