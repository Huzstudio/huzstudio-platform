export type Profile = {
  userId: string;
  email: string;
  emailConfirmed: boolean;
  firstName: string;
  lastName: string;
  birthDate: string | null;
  phoneNumber: string | null;
  countryId: number | null;
  administrativeAreaId: number | null;
  administrativeDistrictId: number | null;
  legacyLocationNeedsReview: boolean;
  hasPhoto: boolean;
};
export type ProfileSnapshot = { profile: Profile; etag: string };
export type AccountSessionSummary = { id: string; createdAt: string; expiresAt: string };
