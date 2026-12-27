# The family's website

A small website to open on any phone, tablet or computer. Little Lights came off on December 27, 2026, at Paul's word. The front page links to one page, which shows each new 3D model beside today's: drag across the picture to compare them.

Railway hosts it from the `family-site` branch, at **[space-dragon-production.up.railway.app](https://space-dragon-production.up.railway.app)**. Anyone with the link can open it, and search engines are asked to skip it.

## How it stays current

**New models appear on their own.** The [asset workshop](../asset-workshop/README.md) adds the newest pictures to the `family-site` branch after every run. The models page asks GitHub for them each time it's opened, so they show up within about five minutes. If GitHub doesn't answer, the page shows the ones it was built with.

**Games, and the pages themselves, change only on purpose.** [toys.json](toys.json) names one exact, checked file for each toy, and the build stops if the file is any different. To publish a newer version:

1. Play it first. Then change its `commit` and `sha256`, and let the workshop run.
2. Ask Claude to point Railway at the newest commit of `family-site`. For an agent, that's `connect-service-source` with the branch and the full `commitSha`.

**Don't use Railway's "Deploy Latest Commit".** It builds the repository's `main` branch instead. That happened on December 24, before anyone had the link, and the site was down for a few minutes. Now Railway stays on one named commit, and a new build has to answer at `/models/` before it replaces the one that's running.

## What it costs

A few cents a month. The service is capped at a quarter gigabyte of memory and half a processor, and it sleeps when nobody's using it. The first visit after a nap takes a second or two. Keep it that small. It shares a monthly spending limit with Paul's other Railway projects, so heavy work belongs on GitHub's computers.

Railway also hosts pages like this one as a [Website](https://docs.railway.com/websites), free and with no charge for traffic. Only its dashboard can make the switch: **space-dragon → Deployments → Switch to Website**. That's optional and NOT TESTED here. Afterwards, check the address and both pages.

## Try it on this computer

```sh
python3 tools/family-site/build.py <workshop's look folder> <workshop's make folder> artifacts/family-site
python3 -m http.server --directory artifacts/family-site 8080   # then open http://localhost:8080
```

## What belongs here

- Things the family can play, and pictures of ordinary objects.
- Never: photos, voices, a family likeness, play notes about the kids, keys or passwords.
- Paul decides what else goes on it. The older browser games and Unity's web version aren't here yet.
