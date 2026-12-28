const newOfferHours = 48;

export function isNewOffer(publishedAt: string | null, now = Date.now()): boolean {
    if (publishedAt === null) return false;
    const age = now - new Date(publishedAt).getTime();
    return age < newOfferHours * 60 * 60 * 1000;
}
