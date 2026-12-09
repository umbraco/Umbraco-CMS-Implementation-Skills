// Shared by server components and client components ("use client" pages import it too).
const base = `${process.env.NEXT_PUBLIC_UMBRACO_URL}/umbraco/delivery/api/v2`;

function isPreview(): boolean {
  // Editors add ?preview=1 to any page URL to see drafts.
  return typeof window !== "undefined" && new URLSearchParams(window.location.search).get("preview") === "1";
}

async function get<T>(path: string): Promise<T> {
  const preview = isPreview();
  const res = await fetch(`${base}${path}`, {
    headers: {
      "Api-Key": process.env.NEXT_PUBLIC_UMBRACO_API_KEY ?? "",
      ...(preview ? { Preview: "true" } : {}),
    },
    next: { revalidate: 3600 },
  });
  if (!res.ok) throw new Error(`Umbraco ${res.status} for ${path}`);
  return res.json() as Promise<T>;
}

export function getPage(path: string) {
  // Hero is a media picker; landing pages also have a 'featuredArticles' content picker.
  return get(`/content/item${path}?expand=property:hero,featuredArticles`);
}

export function getNews(skip = 0) {
  return get(`/content?fetch=children:/news/&sort=updateDate:desc&skip=${skip}&take=10`);
}
